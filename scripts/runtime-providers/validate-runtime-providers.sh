#!/bin/sh
set -eu

ROOT_DIR=$(CDPATH= cd -- "$(dirname -- "$0")/../.." && pwd)
cd "$ROOT_DIR"

COMPANY="${COREVIA_RUNTIME_COMPANY:-nikplus}"
PROJECT="${COREVIA_RUNTIME_PROJECT:-online-shop}"
ENVIRONMENT_NAME="${COREVIA_RUNTIME_ENVIRONMENT:-prd}"
VAULT_MOUNT_EXPECTED="${COREVIA_RUNTIME_VAULT_MOUNT:-${COMPANY}/${PROJECT}}"
LIVE="${1:-}"

failed=0

fail() {
  echo "ERROR: $*" >&2
  failed=1
}

http_status() {
  url=$1
  header_name=${2:-}
  header_value=${3:-}
  if [ -n "$header_name" ]; then
    curl -sS -o /dev/null -w '%{http_code}' -H "${header_name}: ${header_value}" --connect-timeout 10 --max-time 30 "$url" || true
  else
    curl -sS -o /dev/null -w '%{http_code}' --connect-timeout 10 --max-time 30 "$url" || true
  fi
}

check_service() {
  service=$1
  env_file=$2
  appsettings_file=$3

  expected_config="${COMPANY}/${PROJECT}/${ENVIRONMENT_NAME}/${service}"
  expected_secret="${ENVIRONMENT_NAME}/${service}"

  [ -f "$env_file" ] || { fail "$service env file missing: $env_file"; return; }
  [ -f "$appsettings_file" ] || { fail "$service appsettings missing: $appsettings_file"; return; }

  config_prefix=$(sed -n 's/^CONFIG_CENTER_PREFIX=//p' "$env_file" | tail -n 1)
  vault_mount=$(sed -n 's/^VAULT_MOUNT=//p' "$env_file" | tail -n 1)
  secret_path=$(sed -n 's/^SECRET_STORE_PATH=//p' "$env_file" | tail -n 1)

  [ "$config_prefix" = "$expected_config" ] || fail "$service CONFIG_CENTER_PREFIX must be $expected_config, got $config_prefix"
  [ "$vault_mount" = "$VAULT_MOUNT_EXPECTED" ] || fail "$service VAULT_MOUNT must be $VAULT_MOUNT_EXPECTED, got $vault_mount"
  [ "$secret_path" = "$expected_secret" ] || fail "$service SECRET_STORE_PATH must be $expected_secret, got $secret_path"

  case "$secret_path" in
    "$VAULT_MOUNT_EXPECTED"/*) fail "$service SECRET_STORE_PATH must not include VAULT_MOUNT" ;;
  esac

  if grep -Eq '"Mount"[[:space:]]*:|SecretStore:MountPath|SecretStore:Vault:Mount' "$appsettings_file"; then
    fail "$service appsettings must not define Vault mount; use VAULT_MOUNT"
  fi

  if [ "$LIVE" = "--live" ]; then
    : "${CONSUL_HTTP_ADDR:?CONSUL_HTTP_ADDR is required for live validation}"
    : "${CONSUL_HTTP_TOKEN:?CONSUL_HTTP_TOKEN is required for live validation}"
    : "${VAULT_ADDR:?VAULT_ADDR is required for live validation}"
    : "${VAULT_TOKEN:?VAULT_TOKEN is required for live validation}"

    consul_base=${CONSUL_HTTP_ADDR%/}
    vault_base=${VAULT_ADDR%/}
    consul_status=$(http_status "${consul_base}/v1/kv/${expected_config}?recurse=true" "X-Consul-Token" "$CONSUL_HTTP_TOKEN")
    [ "$consul_status" = "200" ] || fail "$service Consul prefix unreadable: $expected_config HTTP $consul_status"

    forbidden_status=$(http_status "${consul_base}/v1/kv/${expected_config}/secret-store/vault/mount" "X-Consul-Token" "$CONSUL_HTTP_TOKEN")
    [ "$forbidden_status" = "404" ] || fail "$service forbidden Consul key exists or is unreadable: ${expected_config}/secret-store/vault/mount HTTP $forbidden_status"

    vault_status=$(http_status "${vault_base}/v1/${VAULT_MOUNT_EXPECTED}/data/${expected_secret}" "X-Vault-Token" "$VAULT_TOKEN")
    [ "$vault_status" = "200" ] || fail "$service Vault path unreadable: ${VAULT_MOUNT_EXPECTED}/data/${expected_secret} HTTP $vault_status"
  fi
}

while IFS='|' read -r service env_file appsettings_file; do
  [ -n "$service" ] || continue
  check_service "$service" "$env_file" "$appsettings_file"
done <<'EOF'
basket-service|BasketService/BasketService.Api/.env|BasketService/BasketService.Api/appsettings.json
catalog-service|CatalogService/CatalogService.Api/.env|CatalogService/CatalogService.Api/appsettings.json
customer-service|CustomerService/CustomerService.Api/.env|CustomerService/CustomerService.Api/appsettings.json
gateway|Gateway/Gateway.Api/.env|Gateway/Gateway.Api/appsettings.json
identity-service|IdentityService/IdentityService.Api/.env|IdentityService/IdentityService.Api/appsettings.json
invoice-service|InvoiceService/InvoiceService.Api/.env|InvoiceService/InvoiceService.Api/appsettings.json
notification-service|NotificationService/NotificationService.Api/.env|NotificationService/NotificationService.Api/appsettings.json
otp-service|OTPService/OTPService.Api/.env|OTPService/OTPService.Api/appsettings.json
order-service|OrderService/OrderService.Api/.env|OrderService/OrderService.Api/appsettings.json
payment-service|PaymentService/PaymentService.Api/.env|PaymentService/PaymentService.Api/appsettings.json
sepidar-gateway|SepidarGateway/SepidarGateway.Api/.env|SepidarGateway/SepidarGateway.Api/appsettings.json
EOF

if [ "$failed" -ne 0 ]; then
  exit 1
fi

echo "Runtime provider shell validation passed for 12 service(s)."
