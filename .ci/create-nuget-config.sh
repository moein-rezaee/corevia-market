#!/bin/sh

# Render an authenticated NuGet configuration without putting credentials in the
# repository or in a Docker image layer. The caller owns the output destination
# and should pass it to BuildKit as a secret.
set -eu

NUGET_SOURCE="${NUGET_SOURCE:-http://nexus.example.invalid:8081/repository/nuget-group/index.json}"
: "${NEXUS_USER:?NEXUS_USER must be set}"
: "${NEXUS_PASSWORD:?NEXUS_PASSWORD must be set}"

xml_escape() {
  printf '%s' "$1" | sed \
    -e 's/&/\&amp;/g' \
    -e 's/</\&lt;/g' \
    -e 's/>/\&gt;/g' \
    -e 's/"/\&quot;/g' \
    -e "s/'/\\&apos;/g"
}

render_config() {
  source_url="$(xml_escape "$NUGET_SOURCE")"
  username="$(xml_escape "$NEXUS_USER")"
  password="$(xml_escape "$NEXUS_PASSWORD")"

  cat <<EOF
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <config>
    <add key="httpRequestTimeout" value="300" />
    <add key="httpRetries" value="10" />
    <add key="maxHttpRequestsPerSource" value="4" />
    <add key="allowInsecureConnections" value="true" />
  </config>
  <packageSources>
    <clear />
    <add key="NexusHosted" value="$source_url" allowInsecureConnections="true" />
  </packageSources>
  <packageSourceCredentials>
    <NexusHosted>
      <add key="Username" value="$username" />
      <add key="ClearTextPassword" value="$password" />
    </NexusHosted>
  </packageSourceCredentials>
  <packageSourceMapping>
    <packageSource key="NexusHosted">
      <package pattern="*" />
    </packageSource>
  </packageSourceMapping>
</configuration>
EOF
}

if [ "$#" -gt 1 ]; then
  echo "usage: $0 [output-file]" >&2
  exit 2
fi

if [ "$#" -eq 1 ]; then
  output_file="$1"
  output_dir="$(dirname "$output_file")"
  mkdir -p "$output_dir"
  umask 077
  render_config > "$output_file"
else
  render_config
fi
