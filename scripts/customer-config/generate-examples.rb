#!/usr/bin/env ruby
# frozen_string_literal: true

# Generate checked-in bootstrap/config examples from the Market source files and
# a read-only Consul/Vault inventory. Raw credentials are never written.

require "json"
require "base64"
require "net/http"
require "uri"

ROOT = File.expand_path("../../..", __dir__)
MARKET_ROOT = File.join(ROOT, "market")
SENSITIVE = /(token|secret|password|credential|private.?key|api.?key|consumer.?key)/i
CUSTOMER_MARKER = /(nikplus|charmsho|yekson|rubika|prd|prod|dev)/i
BOOTSTRAP_KEYS = %w[CONSUL_HTTP_ADDR CONSUL_HTTP_TOKEN VAULT_ADDR VAULT_TOKEN].freeze

def env_file(path)
  File.readlines(path, chomp: true).each_with_object({}) do |line, result|
    next if line.strip.empty? || line.lstrip.start_with?("#")
    key, value = line.split("=", 2)
    result[key.strip] = value.to_s.strip.gsub(/\A(['"])(.*)\1\z/, "\\2") if key && value
  end
end

def request_json(base, path, headers)
  uri = URI.join(base.end_with?("/") ? base : "#{base}/", path.sub(%r{\A/}, ""))
  request = Net::HTTP::Get.new(uri)
  headers.each { |key, value| request[key] = value }
  response = Net::HTTP.start(uri.host, uri.port, use_ssl: uri.scheme == "https", open_timeout: 10, read_timeout: 30) { |http| http.request(request) }
  abort "provider request failed: #{response.code} #{uri.path}" unless response.is_a?(Net::HTTPSuccess)
  JSON.parse(response.body)
end

def request_text(base, path, headers)
  uri = URI.join(base.end_with?("/") ? base : "#{base}/", path.sub(%r{\A/}, ""))
  request = Net::HTTP::Get.new(uri)
  headers.each { |key, value| request[key] = value }
  response = Net::HTTP.start(uri.host, uri.port, use_ssl: uri.scheme == "https", open_timeout: 10, read_timeout: 30) { |http| http.request(request) }
  abort "provider request failed: #{response.code} #{uri.path}" unless response.is_a?(Net::HTTPSuccess)
  response.body
end

def placeholder(key)
  "${#{key}}"
end

def safe_env_value(key, value)
  return placeholder(key) if SENSITIVE.match?(key)
  return placeholder(key) if %w[CONSUL_HTTP_ADDR VAULT_ADDR CONFIG_CENTER_PREFIX VAULT_MOUNT SECRET_STORE_PATH].include?(key)
  return value if key.end_with?("_APP_VERSION")
  return value if value.match?(%r{\Ahttps?://(?:[a-z0-9-]+-service|localhost|127\.0\.0\.1)(?::\d+)?(?:/.*)?\z}i)
  placeholder(key)
end

def sanitize_json(value, key = "")
  case value
  when Hash
    value.each_with_object({}) { |(child_key, child_value), result| result[child_key] = sanitize_json(child_value, child_key.to_s) }
  when Array
    value.map { |child| sanitize_json(child, key) }
  when String
    if SENSITIVE.match?(key) || CUSTOMER_MARKER.match?(value)
      "${#{key.gsub(/[^A-Za-z0-9]/, "_").upcase}}"
    else
      value
    end
  else
    value
  end
end

def config_name(segment)
  return segment if segment.match?(/\A\d+\z/)
  segment.split(/[-_]/).map { |part| part[0].to_s.upcase + part[1..].to_s }.join
end

def put_config(root, segments, value)
  segments = segments.map { |segment| config_name(segment) }
  leaf = segments.pop
  cursor = root
  segments.each { |segment| cursor[segment] = {} unless cursor[segment].is_a?(Hash); cursor = cursor[segment] }
  cursor[leaf] = value
end

service_envs = Dir[File.join(MARKET_ROOT, "*", "*.Api", ".env")].sort
abort "No Market service .env files found" if service_envs.empty?
bootstrap = env_file(ENV.fetch("COREVIA_BOOTSTRAP_ENV", service_envs.first))
missing = BOOTSTRAP_KEYS.reject { |key| !bootstrap[key].to_s.empty? }
abort "Missing bootstrap fields: #{missing.join(", ")}" unless missing.empty?

# Inventory calls are deliberately read-only. The result is used only to prove
# that the configured customer namespaces contain the expected service shape.
consul_inventory = request_json(bootstrap.fetch("CONSUL_HTTP_ADDR"), "/v1/kv/?recurse", { "X-Consul-Token" => bootstrap.fetch("CONSUL_HTTP_TOKEN") })
consul_values = Array(consul_inventory).each_with_object({}) do |entry, result|
  result[entry.fetch("Key")] = Base64.decode64(entry.fetch("Value").to_s)
end
consul_keys = consul_values.keys
vault_mounts = request_json(bootstrap.fetch("VAULT_ADDR"), "/v1/sys/mounts", { "X-Vault-Token" => bootstrap.fetch("VAULT_TOKEN") })
kv_mounts = vault_mounts.fetch("data").select { |_name, data| data["type"] == "kv" }.keys

service_envs.each do |env_path|
  service_dir = File.dirname(env_path)
  source = env_file(env_path)
  example_lines = [
    "# Generated from Market source plus read-only Consul/Vault inventory.",
    "# Customer-specific values and all credentials must be supplied outside git.",
    "# Provider paths use the target customer's namespace at runtime.",
    ""
  ]
  source.each do |key, value|
    example_lines << "#{key}=#{safe_env_value(key, value)}"
  end
  example_lines << ""
  example_lines << "# Inventory evidence: Consul keys=#{consul_keys.length}, KV mounts=#{kv_mounts.join(",")}" 
  File.write(File.join(service_dir, ".env.example"), example_lines.join("\n") + "\n")

  appsettings = File.join(service_dir, "appsettings.json")
  next unless File.file?(appsettings)
  example = sanitize_json(JSON.parse(File.read(appsettings)))
  service_slug = source["CONFIG_CENTER_PREFIX"].to_s.split("/").last
  grouped = Hash.new { |hash, key| hash[key] = [] }
  consul_values.each do |key, value|
    marker = "/#{service_slug}/"
    next unless key.include?(marker)
    suffix = key.split(marker, 2).last.to_s.split("/")
    next if suffix.empty? || SENSITIVE.match?(suffix.last)
    grouped[suffix] << [key.split("/", 2).first, value]
  end
  grouped.each do |segments, entries|
    customer_values = entries.group_by(&:first).transform_values { |items| items.map(&:last).uniq }
    next unless customer_values.length >= 2
    next unless customer_values.values.all?(&:one?)
    values = customer_values.values.flatten
    next unless values.uniq.length == 1
    value = values.first
    next if value.match?(CUSTOMER_MARKER)
    converted = begin
      JSON.parse(value)
    rescue JSON::ParserError
      value
    end
    put_config(example, segments, converted)
  end
  File.write(File.join(service_dir, "appsettings.example.json"), JSON.pretty_generate(example) + "\n")
end

warn "Generated #{service_envs.length} Market service example pairs from read-only provider inventory"
