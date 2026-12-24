#!/bin/sh
set -eu

ROOT_DIR=$(CDPATH= cd -- "$(dirname -- "$0")/../.." && pwd)
cd "$ROOT_DIR"

MODE="ci"
BASE_REF="origin/main"

if [ "${1:-}" = "--staged" ]; then
  MODE="staged"
elif [ "${1:-}" = "--ci" ]; then
  MODE="ci"
fi

if [ -n "${2:-}" ]; then
  BASE_REF="$2"
fi

collect_changed_files() {
  if [ "$MODE" = "staged" ]; then
    git diff --cached --name-only
  else
    merge_base=$(git merge-base "$BASE_REF" HEAD 2>/dev/null || true)
    if [ -n "$merge_base" ]; then
      git diff --name-only "$merge_base"
    else
      git diff --name-only "$BASE_REF" HEAD
    fi
  fi
}

changed_files=$(collect_changed_files)

# `infrastructure/` and `../corevia-nikplus-ui/` are independent source repositories with their own CI/CD.
changed_files=$(printf '%s\n' "$changed_files" | grep -Ev '^(infrastructure/|../corevia-nikplus-ui/)' || true)

if [ -z "$changed_files" ]; then
  echo "No changed files detected."
  exit 0
fi

echo "Changed files:"
printf '%s\n' "$changed_files"

is_code_change() {
  list=$1
  printf '%s\n' "$list" |
    grep -E '\.(cs|ts|tsx|vue|js|jsx|yml|yaml|json|proto|sql)$' |
    grep -Ev '(^|/)docs/|\.md$|appsettings\.example\.json$' >/dev/null
}

has_version_bump() {
  list=$1
  printf '%s\n' "$list" | grep -E '(^|/)Directory\.Build\.props$|\.csproj$|^package\.json$|^../corevia-nikplus-ui/package\.json$|\.env$' | grep -Ev '\.env\.example$' >/dev/null
}

has_docs_update() {
  list=$1
  printf '%s\n' "$list" | grep -E '\.md$' >/dev/null
}

has_spec_update() {
  list=$1
  spec_pattern=$2
  printf '%s\n' "$list" | grep -E "$spec_pattern" >/dev/null
}

path_has_non_doc_change() {
  list=$1
  path_pattern=$2
  printf '%s\n' "$list" \
    | grep -E "$path_pattern" \
    | grep -Ev '(^|/)docs/|(^|/)README(\.fa)?\.md$|\.md$|(^|/)AGENTS\.md$|\.env(\.example|\.bak)?$|appsettings\.example\.json$|\.csproj$' \
    >/dev/null
}

policy_failed=0

require_changed_file() {
  list=$1
  required_path=$2
  label=$3

  if printf '%s\n' "$list" | grep -Fx "$required_path" >/dev/null; then
    echo "OK: ${label} version source updated (${required_path})."
  else
    echo "ERROR: ${label} changed but required version source was not updated: ${required_path}"
    policy_failed=1
  fi
}

check_service_version_bumps() {
  list=$1

  while IFS='|' read -r service_root env_file csproj_file; do
    [ -n "$service_root" ] || continue
    if path_has_non_doc_change "$list" "^${service_root}/"; then
      require_changed_file "$list" "$env_file" "$service_root"
      require_changed_file "$list" "$csproj_file" "$service_root"
    fi
  done <<'EOF'
BasketService|BasketService/BasketService.Api/.env|BasketService/BasketService.Api/BasketService.Api.csproj
CatalogService|CatalogService/CatalogService.Api/.env|CatalogService/CatalogService.Api/CatalogService.Api.csproj
CustomerService|CustomerService/CustomerService.Api/.env|CustomerService/CustomerService.Api/CustomerService.Api.csproj
DidarSyncService|DidarSyncService/DidarSyncService.Api/.env|DidarSyncService/DidarSyncService.Api/DidarSyncService.Api.csproj
Gateway|Gateway/Gateway.Api/.env|Gateway/Gateway.Api/Gateway.Api.csproj
IdentityService|IdentityService/IdentityService.Api/.env|IdentityService/IdentityService.Api/IdentityService.Api.csproj
InvoiceService|InvoiceService/InvoiceService.Api/.env|InvoiceService/InvoiceService.Api/InvoiceService.Api.csproj
NotificationService|NotificationService/NotificationService.Api/.env|NotificationService/NotificationService.Api/NotificationService.Api.csproj
OrderService|OrderService/OrderService.Api/.env|OrderService/OrderService.Api/OrderService.Api.csproj
OTPService|OTPService/OTPService.Api/.env|OTPService/OTPService.Api/OTPService.Api.csproj
SepidarGateway|SepidarGateway/SepidarGateway.Api/.env|SepidarGateway/SepidarGateway.Api/SepidarGateway.Api.csproj
EOF
}

check_extension_version_bumps() {
  list=$1

  while IFS='|' read -r extension_root csproj_file; do
    [ -n "$extension_root" ] || continue
    if path_has_non_doc_change "$list" "^${extension_root}/"; then
      require_changed_file "$list" "$csproj_file" "$extension_root"
    fi
  done <<'EOF'
shared/BusinessId|shared/BusinessId/BusinessId.csproj
shared/CacheService|shared/CacheService/CacheService.csproj
shared/CDCExtension|shared/CDCExtension/CDCExtension.csproj
shared/ConfigCenterExtension|shared/ConfigCenterExtension/ConfigCenterExtension.csproj
shared/ConfigLoaderExtension|shared/ConfigLoaderExtension/ConfigLoaderExtension.csproj
shared/DataSyncExtension|shared/DataSyncExtension/DataSyncExtension.csproj
shared/ErrorHandling|shared/ErrorHandling/ErrorHandling.csproj
shared/EventBus|shared/EventBus/EventBus.csproj
shared/HttpClientRestExtension|shared/HttpClientRestExtension/HttpClientRestExtension.csproj
shared/JwtSecurityExtension|shared/JwtSecurityExtension/JwtSecurityExtension.csproj
shared/Logging|shared/Logging/Logging.csproj
shared/MessagingProvider|shared/MessagingProvider/MessagingProvider.csproj
shared/ProviderPolicy|shared/ProviderPolicy/ProviderPolicy.csproj
shared/PushNotificationExtension|shared/PushNotificationExtension/PushNotificationExtension.csproj
shared/SecretStoreExtension|shared/SecretStoreExtension/SecretStoreExtension.csproj
shared/SepidarExtension|shared/SepidarExtension/SepidarExtension.csproj
shared/ServiceAuthExtension|shared/ServiceAuthExtension/ServiceAuthExtension.csproj
shared/ServiceDiscoveryExtension|shared/ServiceDiscoveryExtension/ServiceDiscoveryExtension.csproj
shared/SmsProvider|shared/SmsProvider/SmsProvider.csproj
shared/Swagger|shared/Swagger/Swagger.csproj
EOF
}

if ! is_code_change "$changed_files"; then
  echo "No non-doc code changes detected."
  exit 0
fi

if ! has_version_bump "$changed_files"; then
  echo "ERROR: Code changed but no version source changed (.csproj/package.json/.env)."
  policy_failed=1
else
  echo "OK: Version source changes detected."
fi

check_service_version_bumps "$changed_files"
check_extension_version_bumps "$changed_files"

if path_has_non_doc_change "$changed_files" '^(\.gitlab-ci.*|scripts/|package\.json$|docs-site/|docker-compose\.yml$)'; then
  require_changed_file "$changed_files" "package.json" "Repository-level governance"
fi

if ! has_docs_update "$changed_files"; then
  echo "ERROR: Code changed but no markdown documentation updated."
  policy_failed=1
else
  echo "OK: Documentation changes detected."
fi

if printf '%s\n' "$changed_files" | grep -E '^(BasketService|CatalogService|CustomerService|Gateway|IdentityService|InvoiceService|NotificationService|OrderService|OTPService|PaymentService|SepidarGateway)/.*\.(cs|json|yml|yaml)$' >/dev/null; then
  if ! has_spec_update "$changed_files" '^(docs/specs/|[^/]+/docs/specs/).+\.md$'; then
    echo "ERROR: Backend/service code changed but no specs updated under docs/specs or <Service>/docs/specs."
    policy_failed=1
  else
    echo "OK: Backend/service specs update detected."
  fi
fi

if printf '%s\n' "$changed_files" | grep -E '^(\.gitlab-ci.*|scripts/.*\.(sh|py)|package\.json|docs-site/)$' >/dev/null; then
  if ! has_spec_update "$changed_files" '^docs/specs/.+\.md$'; then
    echo "ERROR: Repository-level CI/workflow changed but no global docs/specs update detected."
    policy_failed=1
  else
    echo "OK: Global specs update detected for repository-level workflow change."
  fi
fi

if [ "$policy_failed" -ne 0 ]; then
  exit 1
fi

echo "Change policy checks passed."
