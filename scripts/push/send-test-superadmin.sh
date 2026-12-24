#!/usr/bin/env bash
set -euo pipefail

GATEWAY_URL="${GATEWAY_URL:-http://198.51.100.155:5280}"
NOTIFICATION_URL="${NOTIFICATION_URL:-http://198.51.100.155:5260}"
PHONE="${PHONE:-09150501658}"
IDENTITY_PORT="${IDENTITY_PORT:-5280}"
SERVER="${SERVER:-198.51.100.155}"

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
VERIFY_SCRIPT="${VERIFY_SCRIPT:-${SCRIPT_DIR}/../verify-user/verify.sh}"

ACCESS_TOKEN="${ACCESS_TOKEN:-}"

if [[ -z "${ACCESS_TOKEN}" ]]; then
  if [[ ! -x "${VERIFY_SCRIPT}" ]]; then
    echo "verify script not found or not executable: ${VERIFY_SCRIPT}"
    echo "Try: chmod +x ${VERIFY_SCRIPT}"
    exit 1
  fi

echo "1) Getting SuperAdmin token using verify-user script..."
set +e
VERIFY_JSON="$("${VERIFY_SCRIPT}" "${PHONE}" -s "${SERVER}" -p "${IDENTITY_PORT}" --json 2>/dev/null)"
VERIFY_EXIT=$?
set -e

if [[ ${VERIFY_EXIT} -ne 0 || -z "${VERIFY_JSON}" ]]; then
  echo "verify-user script failed; falling back to manual OTP via Gateway..."
  curl -fsS \
    -X POST "${GATEWAY_URL}/v1/api/Identity/Send" \
    -H 'Content-Type: application/json' \
    -d "{\"phoneNumber\":\"${PHONE}\"}" >/dev/null

  read -r -p "Enter OTP code (from SMS): " CODE

  VERIFY_JSON="$(
    curl -fsS \
      -X POST "${GATEWAY_URL}/v1/api/Identity/Verify" \
      -H 'Content-Type: application/json' \
      -d "{\"phoneNumber\":\"${PHONE}\",\"code\":\"${CODE}\"}"
  )"
fi

  ACCESS_TOKEN="$(python3 -c 'import json,sys,re; s=sys.stdin.read().strip(); m=re.search(r"\\{.*\\}", s, re.S); s=m.group(0) if m else s; print(json.loads(s).get("accessToken",""))' <<< "${VERIFY_JSON}")"
  if [[ -z "${ACCESS_TOKEN}" ]]; then
    echo "Could not parse accessToken from verify-user output:"
    echo "${VERIFY_JSON}"
    exit 1
  fi
fi

echo
echo "ACCESS_TOKEN:"
echo "${ACCESS_TOKEN}"
echo

echo "3) Sending test push (broadcast=true) ..."
PUSH_BASE="${GATEWAY_URL}"
if ! curl -fsS -o /dev/null "${GATEWAY_URL}/v1/api/Push/vapid-public-key" 2>/dev/null; then
  PUSH_BASE="${NOTIFICATION_URL}"
fi

echo "   Using push base: ${PUSH_BASE}"
echo
echo "curl -X POST \"${PUSH_BASE}/v1/api/Push/send\" \\"
echo "  -H \"Authorization: Bearer ${ACCESS_TOKEN}\" \\"
echo "  -H 'Content-Type: application/json' \\"
echo "  -d '{\"broadcast\":true,\"title\":\"تست نوتیفیکیشن\",\"body\":\"این یک پیام تستی از سمت سرور است.\",\"url\":\"/install?push=test\",\"icon\":\"/icons/icon-192.png\"}'"
echo

curl -fsS \
  -X POST "${PUSH_BASE}/v1/api/Push/send" \
  -H "Authorization: Bearer ${ACCESS_TOKEN}" \
  -H 'Content-Type: application/json' \
  -d '{
    "broadcast": true,
    "title": "تست نوتیفیکیشن",
    "body": "این یک پیام تستی از سمت سرور است.",
    "url": "/install?push=test",
    "icon": "/icons/icon-192.png"
  }'

echo
echo "Done."
