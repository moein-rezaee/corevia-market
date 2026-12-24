#!/usr/bin/env ruby
# frozen_string_literal: true

require "json"
require "open3"

ROOT = File.expand_path("../..", __dir__)

def env_keys(path)
  File.readlines(path, chomp: true).each_with_object([]) do |line, keys|
    next if line.strip.empty? || line.lstrip.start_with?("#")

    key, = line.split("=", 2)
    keys << key.strip if key&.match?(/\A[A-Za-z_][A-Za-z0-9_]*\z/)
  end.uniq
end

def json_keys(value, prefix = [], result = [])
  case value
  when Hash
    value.each { |key, child| json_keys(child, prefix + [key.to_s], result) }
  when Array
    value.each_with_index { |child, index| json_keys(child, prefix + [index.to_s], result) }
  else
    result << prefix.join(":")
  end
  result
end

def changed_files
  base = ENV["CI_MERGE_REQUEST_DIFF_BASE_SHA"]
  base = ENV["CI_COMMIT_BEFORE_SHA"] if base.to_s.empty?
  return [] if base.to_s.empty? || base.match?(/\A0+\z/)

  output, status = Open3.capture2e("git", "-C", ROOT, "diff", "--name-only", base, "HEAD")
  abort "Unable to inspect changed files: #{output}" unless status.success?
  output.lines.map(&:strip).reject(&:empty?)
end

errors = []
changed = changed_files
service_dirs = (
  Dir[File.join(ROOT, "*", "*.Api", ".env")].map { |path| File.dirname(path) } +
  Dir[File.join(ROOT, "*", "*.Api", "appsettings.json")].map { |path| File.dirname(path) }
).uniq.sort

abort "No Market API configuration contracts found" if service_dirs.empty?

service_dirs.each do |service_dir|
  relative_dir = service_dir.delete_prefix("#{ROOT}/")
  env = File.join(service_dir, ".env")
  env_example = File.join(service_dir, ".env.example")
  appsettings = File.join(service_dir, "appsettings.json")
  appsettings_example = File.join(service_dir, "appsettings.example.json")

  if File.file?(env)
    if !File.file?(env_example)
      errors << "#{relative_dir}/.env.example is mandatory and cannot be deleted"
    else
      missing = env_keys(env) - env_keys(env_example)
      errors << "#{relative_dir}/.env.example is missing keys: #{missing.sort.join(', ')}" unless missing.empty?
    end
  end

  if File.file?(appsettings)
    if !File.file?(appsettings_example)
      errors << "#{relative_dir}/appsettings.example.json is mandatory and cannot be deleted"
    else
      begin
        source_keys = json_keys(JSON.parse(File.read(appsettings)))
        example_keys = json_keys(JSON.parse(File.read(appsettings_example)))
        missing = source_keys - example_keys
        errors << "#{relative_dir}/appsettings.example.json is missing keys: #{missing.sort.join(', ')}" unless missing.empty?
      rescue JSON::ParserError => error
        errors << "#{relative_dir}: invalid JSON example contract: #{error.message}"
      end
    end
  end

  next if changed.empty?

  {
    ".env" => ".env.example",
    "appsettings.json" => "appsettings.example.json"
  }.each do |source_name, example_name|
    source_path = "#{relative_dir}/#{source_name}"
    example_path = "#{relative_dir}/#{example_name}"
    if changed.include?(source_path) && !changed.include?(example_path)
      errors << "#{source_path} changed without updating #{example_path}"
    end
  end
end

unless errors.empty?
  warn "Configuration example validation failed:\n- #{errors.join("\n- ")}"
  exit 1
end

puts "Configuration example validation passed for #{service_dirs.length} Market API services."
