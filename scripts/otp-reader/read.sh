#!/bin/bash

#===============================================================================
#  OTP Code Reader - NikPlus
#===============================================================================
#
#  Read OTP code from Redis cache (for already sent codes)
#
#===============================================================================

set -e

# ─────────────────────────────────────────────────────────────────────────────
# Colors and Icons
# ─────────────────────────────────────────────────────────────────────────────
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
CYAN='\033[0;36m'
WHITE='\033[1;37m'
NC='\033[0m'
BOLD='\033[1m'

ICON_KEY="🔑"
ICON_CHECK="✅"
ICON_ERROR="❌"

# ─────────────────────────────────────────────────────────────────────────────
# Default Settings
# ─────────────────────────────────────────────────────────────────────────────
DEFAULT_SERVER="87.107.8.155"
DEFAULT_SSH_USER="leader"
DEFAULT_SSH_KEY="${DEPLOY_SSH_KEY:-$HOME/.ssh/ar-online-shop-privatekey.pem}"
DEFAULT_SSH_PASSWORD="${OTP_READER_SSH_PASSWORD:-${SSH_PASSWORD:-}}"
DEFAULT_REDIS_PASSWORD=''
DEFAULT_ENCRYPTION_KEY=''
DEFAULT_VAULT_ADDR="${OTP_READER_VAULT_ADDR:-${VAULT_ADDR:-http://127.0.0.1:8200}}"
DEFAULT_VAULT_MOUNT="${OTP_READER_VAULT_MOUNT:-nikplus/online-shop}"
DEFAULT_VAULT_PATH="${OTP_READER_VAULT_PATH:-prd/otp-service}"
DEFAULT_VAULT_TOKEN="${OTP_READER_VAULT_TOKEN:-${VAULT_TOKEN:-hvs.C5K6fW2khwsP2Ex0zDlV8Yvg}}"

# ─────────────────────────────────────────────────────────────────────────────
# Helper Functions
# ─────────────────────────────────────────────────────────────────────────────

usage() {
    echo -e "${BOLD}Usage:${NC}"
    echo -e "  $0 <phone_number> [options]"
    echo ""
    echo -e "${BOLD}Options:${NC}"
    echo -e "  ${CYAN}-s, --server${NC}      Server address (default: ${DEFAULT_SERVER})"
    echo -e "  ${CYAN}-u, --ssh-user${NC}    SSH user (default: ${DEFAULT_SSH_USER})"
    echo -e "  ${CYAN}-i, --identity-file${NC} SSH private key path (default: ${DEFAULT_SSH_KEY})"
    echo -e "  ${CYAN}-w, --ssh-password${NC} SSH password (default: OTP_READER_SSH_PASSWORD/SSH_PASSWORD env)"
    echo -e "  ${CYAN}-k, --key${NC}         Cache encryption key"
    echo -e "  ${CYAN}-r, --redis-pass${NC}  Redis password"
    echo -e "  ${CYAN}-q, --quiet${NC}       Output only the OTP code"
    echo -e "  ${CYAN}-h, --help${NC}        Show this help"
    echo ""
    echo -e "${BOLD}Examples:${NC}"
    echo -e "  $0 09123456789"
    echo -e "  $0 09123456789 --quiet"
    echo -e "  $0 09123456789 -s 192.168.1.100"
    echo ""
}

decrypt_otp() {
    local encrypted=$1
    local key=$2

    # Redis output may include a trailing newline; keep payload on one line for safe parsing.
    local encrypted_clean
    encrypted_clean="$(echo -n "$encrypted" | tr -d '\r\n')"

    if python3 -c "import cryptography" 2>/dev/null; then
        python3 -c 'from cryptography.hazmat.primitives.ciphers import Cipher, algorithms, modes
from cryptography.hazmat.primitives import padding
import hashlib
import base64
import sys

try:
    key = sys.argv[1]
    encrypted = sys.argv[2].strip()
    key_bytes = hashlib.sha256(key.encode("utf-8")).digest()
    payload = base64.b64decode(encrypted, validate=True)
    if len(payload) < 32 or (len(payload) - 16) % 16 != 0:
        raise ValueError("invalid AES-CBC payload length")
    iv = payload[:16]
    ciphertext = payload[16:]
    cipher = Cipher(algorithms.AES(key_bytes), modes.CBC(iv))
    decryptor = cipher.decryptor()
    padded_data = decryptor.update(ciphertext) + decryptor.finalize()
    unpadder = padding.PKCS7(128).unpadder()
    data = unpadder.update(padded_data) + unpadder.finalize()
    result = data.decode("utf-8").strip("\"")
    print(result)
except Exception as e:
    print(f"DECRYPT_ERROR: {e}", file=sys.stderr)
    sys.exit(1)' "$key" "$encrypted_clean"
        return
    fi

    if command -v openssl >/dev/null 2>&1 && command -v xxd >/dev/null 2>&1; then
        local payload_hex
        payload_hex="$(echo -n "$encrypted_clean" | base64 -d 2>/dev/null | xxd -p -c 256 | tr -d '\r\n')"

        if [[ -z "$payload_hex" || ${#payload_hex} -le 32 ]]; then
            echo "DECRYPT_ERROR: invalid encrypted payload" >&2
            return 1
        fi

        local iv_hex="${payload_hex:0:32}"
        local ciphertext_hex="${payload_hex:32}"
        local key_hex
        key_hex="$(printf '%s' "$key" | openssl dgst -sha256 -binary | xxd -p -c 256 | tr -d '\r\n')"

        local decrypted
        decrypted="$(printf '%s' "$ciphertext_hex" | xxd -r -p | openssl enc -d -aes-256-cbc -K "$key_hex" -iv "$iv_hex" 2>/dev/null)" || {
            echo "DECRYPT_ERROR: openssl decrypt failed" >&2
            return 1
        }

        printf '%s\n' "${decrypted%\"}" | sed 's/^"//'
        return
    fi

    echo "DECRYPT_ERROR: neither python3 cryptography nor openssl+xxd is available" >&2
    return 1
}

fetch_secrets_from_remote_vault() {
    local ssh_target=$1
    local vault_addr=$2
    local vault_mount=$3
    local vault_path=$4
    local vault_token=$5

    [[ -z "$vault_token" ]] && return 1

    local remote_cmd
    remote_cmd="python3 - \"$vault_addr\" \"$vault_mount\" \"$vault_path\" \"$vault_token\" <<'PY'
import json, urllib.request, sys
va=sys.argv[1].rstrip('/')
mount=sys.argv[2].strip('/')
path=sys.argv[3].strip('/')
token=sys.argv[4]
req=urllib.request.Request(f\"{va}/v1/{mount}/data/{path}\", headers={\"X-Vault-Token\": token})
with urllib.request.urlopen(req, timeout=10) as r:
    payload=json.loads(r.read().decode())
data=payload.get('data',{}).get('data',{})
print((data.get('CACHE_ENCRYPTION_KEY') or '').strip())
print((data.get('REDIS_PASSWORD') or '').strip())
PY"

    local opts=(
        -o ConnectTimeout=10
        -o LogLevel=ERROR
        -o StrictHostKeyChecking=no
        -o UserKnownHostsFile=/dev/null
    )
    if [[ -n "$SSH_KEY" ]]; then
        local expanded_key="${SSH_KEY/#\~/$HOME}"
        if [[ -f "$expanded_key" ]]; then
            opts+=(-i "$expanded_key")
        fi
    fi

    if [[ -n "$SSH_PASSWORD" ]]; then
        export OTP_READER_VAULT_SSH_TARGET="$ssh_target"
        export OTP_READER_VAULT_REMOTE_CMD="$remote_cmd"
        export OTP_READER_VAULT_SSH_PASSWORD_RUNTIME="$SSH_PASSWORD"
        expect <<'EOF' 2>/dev/null || return 1
log_user 0
set timeout 30
spawn ssh \
    -o ConnectTimeout=10 \
    -o LogLevel=ERROR \
    -o StrictHostKeyChecking=no \
    -o UserKnownHostsFile=/dev/null \
    $env(OTP_READER_VAULT_SSH_TARGET) $env(OTP_READER_VAULT_REMOTE_CMD)
expect {
    -re "(?i)password:" { send -- "$env(OTP_READER_VAULT_SSH_PASSWORD_RUNTIME)\r"; exp_continue }
    timeout { exit 124 }
    eof
}
catch wait result
set exit_status [lindex $result 3]
puts -nonewline $expect_out(buffer)
exit $exit_status
EOF
    else
        ssh "${opts[@]}" "$ssh_target" "$remote_cmd" 2>/dev/null || return 1
    fi
}

fetch_secrets_from_local_vault() {
    local vault_addr=$1
    local vault_mount=$2
    local vault_path=$3
    local vault_token=$4

    [[ -z "$vault_token" ]] && return 1

    python3 - "$vault_addr" "$vault_mount" "$vault_path" "$vault_token" <<'PY' 2>/dev/null || return 1
import json, urllib.request, sys
va=sys.argv[1].rstrip('/')
mount=sys.argv[2].strip('/')
path=sys.argv[3].strip('/')
token=sys.argv[4]
req=urllib.request.Request(f"{va}/v1/{mount}/data/{path}", headers={"X-Vault-Token": token})
with urllib.request.urlopen(req, timeout=10) as r:
    payload=json.loads(r.read().decode())
data=payload.get('data',{}).get('data',{})
print((data.get('CACHE_ENCRYPTION_KEY') or '').strip())
print((data.get('REDIS_PASSWORD') or '').strip())
PY
}

extract_encrypted_payload() {
    # Keep only a structurally valid Base64 line. Password prompts, host-key
    # warnings and redis-cli diagnostics can otherwise be mistaken for payload.
    local raw=$1
    echo "$raw" \
        | sed '/^Warning: Using a password with .* may not be safe\\.$/d' \
        | sed '/^Warning: /d' \
        | sed '/^$/d' \
        | tr -d '\r' \
        | grep -E '^[A-Za-z0-9+/]+={0,2}$' \
        | awk 'length($0) % 4 == 0' \
        | tail -n 1 \
        | tr -d '\n'
}

# ─────────────────────────────────────────────────────────────────────────────
# Argument Parsing
# ─────────────────────────────────────────────────────────────────────────────

PHONE=""
SERVER="$DEFAULT_SERVER"
SSH_USER="$DEFAULT_SSH_USER"
SSH_KEY="$DEFAULT_SSH_KEY"
SSH_PASSWORD="$DEFAULT_SSH_PASSWORD"
REDIS_PASSWORD="$DEFAULT_REDIS_PASSWORD"
ENCRYPTION_KEY="$DEFAULT_ENCRYPTION_KEY"
VAULT_ADDR_VALUE="$DEFAULT_VAULT_ADDR"
VAULT_MOUNT_VALUE="$DEFAULT_VAULT_MOUNT"
VAULT_PATH_VALUE="$DEFAULT_VAULT_PATH"
VAULT_TOKEN_VALUE="$DEFAULT_VAULT_TOKEN"
QUIET=false

while [[ $# -gt 0 ]]; do
    case $1 in
        -s|--server)
            SERVER="$2"
            shift 2
            ;;
        -u|--ssh-user)
            SSH_USER="$2"
            shift 2
            ;;
        -i|--identity-file)
            SSH_KEY="$2"
            shift 2
            ;;
        -w|--ssh-password)
            SSH_PASSWORD="$2"
            shift 2
            ;;
        -k|--key)
            ENCRYPTION_KEY="$2"
            shift 2
            ;;
        -r|--redis-pass)
            REDIS_PASSWORD="$2"
            shift 2
            ;;
        --vault-addr)
            VAULT_ADDR_VALUE="$2"
            shift 2
            ;;
        --vault-mount)
            VAULT_MOUNT_VALUE="$2"
            shift 2
            ;;
        --vault-path)
            VAULT_PATH_VALUE="$2"
            shift 2
            ;;
        --vault-token)
            VAULT_TOKEN_VALUE="$2"
            shift 2
            ;;
        -q|--quiet)
            QUIET=true
            shift
            ;;
        -h|--help)
            usage
            exit 0
            ;;
        -*)
            echo -e "${RED}${ICON_ERROR} Invalid option: $1${NC}"
            usage
            exit 1
            ;;
        *)
            if [[ -z "$PHONE" ]]; then
                PHONE="$1"
            fi
            shift
            ;;
    esac
done

IS_LOCAL_TARGET=false
if [[ "$SERVER" == "127.0.0.1" || "$SERVER" == "localhost" || "$SERVER" == "::1" ]]; then
    IS_LOCAL_TARGET=true
fi

# ─────────────────────────────────────────────────────────────────────────────
# Validation
# ─────────────────────────────────────────────────────────────────────────────

if [[ -z "$PHONE" ]]; then
    echo -e "${RED}${ICON_ERROR} Phone number is required!${NC}"
    usage
    exit 1
fi

if [[ ! "$PHONE" =~ ^09[0-9]{9}$ ]]; then
    echo -e "${RED}${ICON_ERROR} Invalid phone number format! (example: 09123456789)${NC}"
    exit 1
fi

if ! command -v python3 &> /dev/null; then
    echo -e "${RED}${ICON_ERROR} Python3 is not installed!${NC}"
    exit 1
fi

if ! python3 -c "import cryptography" 2>/dev/null && ! { command -v openssl >/dev/null 2>&1 && command -v xxd >/dev/null 2>&1; }; then
    echo -e "${RED}${ICON_ERROR} No supported OTP decryptor is available!${NC}"
    echo -e "${BLUE}ℹ️  Install with: pip3 install cryptography${NC}"
    echo -e "${BLUE}ℹ️  Or ensure both openssl and xxd are available locally${NC}"
    exit 1
fi

if [[ "$IS_LOCAL_TARGET" == false && -n "$SSH_PASSWORD" ]] && ! command -v expect >/dev/null 2>&1; then
    echo -e "${RED}${ICON_ERROR} expect is required for password-based SSH mode!${NC}"
    exit 1
fi

# If key/pass are not provided explicitly, resolve them from remote Vault.
if [[ -z "$ENCRYPTION_KEY" || -z "$REDIS_PASSWORD" ]]; then
    if [[ "$IS_LOCAL_TARGET" == true ]]; then
        SECRETS_OUTPUT="$(fetch_secrets_from_local_vault "$VAULT_ADDR_VALUE" "$VAULT_MOUNT_VALUE" "$VAULT_PATH_VALUE" "$VAULT_TOKEN_VALUE")" || {
            [[ "$QUIET" == false ]] && echo -e "${RED}${ICON_ERROR} Failed to load CACHE_ENCRYPTION_KEY/REDIS_PASSWORD from local Vault.${NC}"
            exit 1
        }
    else
        SECRETS_OUTPUT="$(fetch_secrets_from_remote_vault "${SSH_USER}@${SERVER}" "$VAULT_ADDR_VALUE" "$VAULT_MOUNT_VALUE" "$VAULT_PATH_VALUE" "$VAULT_TOKEN_VALUE")" || {
            [[ "$QUIET" == false ]] && echo -e "${RED}${ICON_ERROR} Failed to load CACHE_ENCRYPTION_KEY/REDIS_PASSWORD from Vault.${NC}"
            exit 1
        }
    fi

    SECRETS_OUTPUT="$(printf '%s\n' "$SECRETS_OUTPUT" \
        | tr -d '\r' \
        | sed '/^[[:space:]]*$/d' \
        | tail -n 2)"
    VAULT_ENCRYPTION_KEY="$(printf '%s\n' "$SECRETS_OUTPUT" | sed -n '1p')"
    VAULT_REDIS_PASSWORD="$(printf '%s\n' "$SECRETS_OUTPUT" | sed -n '2p')"

    [[ -z "$ENCRYPTION_KEY" ]] && ENCRYPTION_KEY="$VAULT_ENCRYPTION_KEY"
    [[ -z "$REDIS_PASSWORD" ]] && REDIS_PASSWORD="$VAULT_REDIS_PASSWORD"

    if [[ -z "$ENCRYPTION_KEY" || -z "$REDIS_PASSWORD" ]]; then
        [[ "$QUIET" == false ]] && echo -e "${RED}${ICON_ERROR} Vault did not return required CACHE_ENCRYPTION_KEY/REDIS_PASSWORD.${NC}"
        exit 1
    fi
fi

# ─────────────────────────────────────────────────────────────────────────────
# Read OTP
# ─────────────────────────────────────────────────────────────────────────────

SSH_OPTS=(
    -o ConnectTimeout=10
    -o LogLevel=ERROR
    -o StrictHostKeyChecking=no
    -o UserKnownHostsFile=/dev/null
)

if [[ "$IS_LOCAL_TARGET" == false && -n "$SSH_KEY" ]]; then
    EXPANDED_SSH_KEY="${SSH_KEY/#\~/$HOME}"
    if [[ -f "$EXPANDED_SSH_KEY" ]]; then
        SSH_OPTS+=(-i "$EXPANDED_SSH_KEY")
    elif [[ -z "$SSH_PASSWORD" && "$QUIET" == false ]]; then
        echo -e "${YELLOW}${ICON_ERROR} SSH key file not found: ${EXPANDED_SSH_KEY}${NC}"
        exit 1
    elif [[ -z "$SSH_PASSWORD" ]]; then
        exit 1
    fi
fi

# Read encrypted OTP from Redis (avoid silent exit due to set -e)
# Retry briefly (on the server side) because OTP may be written a moment after Send.
MAX_RETRIES=8
RETRY_DELAY_SECONDS=0.5

REMOTE_CMD="docker exec redis sh -lc 'for i in \$(seq 1 ${MAX_RETRIES}); do v=\$(redis-cli --raw -a \"${REDIS_PASSWORD}\" GET \"otp:${PHONE}\" 2>/dev/null | tr -d \"\\r\\n\"); if [ -n \"\$v\" ]; then echo \"\$v\"; exit 0; fi; sleep ${RETRY_DELAY_SECONDS}; done; exit 0'"

set +e
if [[ "$IS_LOCAL_TARGET" == true ]]; then
    SSH_OUTPUT=$(bash -lc "$REMOTE_CMD" 2>&1)
    SSH_EXIT=$?
elif [[ -n "$SSH_PASSWORD" ]]; then
    export OTP_READER_SSH_TARGET="${SSH_USER}@${SERVER}"
    export OTP_READER_REMOTE_CMD="${REMOTE_CMD}"
    export OTP_READER_SSH_PASSWORD_RUNTIME="${SSH_PASSWORD}"
    SSH_OUTPUT=$(expect <<EOF 2>&1
log_user 0
set timeout 20
spawn ssh \
    -o ConnectTimeout=10 \
    -o LogLevel=ERROR \
    -o StrictHostKeyChecking=no \
    -o UserKnownHostsFile=/dev/null \
    \$env(OTP_READER_SSH_TARGET) \$env(OTP_READER_REMOTE_CMD)
expect {
    -re "(?i)password:" { send -- "\$env(OTP_READER_SSH_PASSWORD_RUNTIME)\r"; exp_continue }
    eof
}
catch wait result
set exit_status [lindex \$result 3]
puts -nonewline \$expect_out(buffer)
exit \$exit_status
EOF
)
    SSH_EXIT=$?
else
    SSH_OPTS=( -o BatchMode=yes "${SSH_OPTS[@]}" )
    SSH_OUTPUT=$(ssh "${SSH_OPTS[@]}" "${SSH_USER}@${SERVER}" "$REMOTE_CMD" 2>&1)
    SSH_EXIT=$?
fi
set -e

if [[ $SSH_EXIT -ne 0 ]]; then
    if [[ "$QUIET" == true ]]; then
        exit 1
    else
        if [[ "$IS_LOCAL_TARGET" == true ]]; then
            echo -e "${RED}${ICON_ERROR} Cannot read OTP from local Redis container!${NC}"
        else
            echo -e "${RED}${ICON_ERROR} Cannot read OTP from server via SSH!${NC}"
            echo -e "${BLUE}ℹ️  SSH target: ${SSH_USER}@${SERVER}${NC}"
        fi
        echo -e "${BLUE}ℹ️  Error: ${SSH_OUTPUT}${NC}"
        exit 1
    fi
fi

ENCRYPTED_OTP="$(extract_encrypted_payload "$SSH_OUTPUT")"

if [[ -z "$ENCRYPTED_OTP" || "$ENCRYPTED_OTP" == "nil" || "$ENCRYPTED_OTP" == "(nil)" ]]; then
    if [[ "$QUIET" == true ]]; then
        exit 1
    else
        echo -e "${RED}${ICON_ERROR} OTP code not found for: ${PHONE}${NC}"
        exit 1
    fi
fi

# Decrypt
OTP_CODE=$(decrypt_otp "$ENCRYPTED_OTP" "$ENCRYPTION_KEY")

if [[ -z "$OTP_CODE" || "$OTP_CODE" == DECRYPT_ERROR* ]]; then
    if [[ "$QUIET" == true ]]; then
        exit 1
    else
        echo -e "${RED}${ICON_ERROR} Error decrypting OTP code!${NC}"
        exit 1
    fi
fi

# Output
if [[ "$QUIET" == true ]]; then
    echo "$OTP_CODE"
    if command -v pbcopy >/dev/null 2>&1; then
        echo -n "$OTP_CODE" | pbcopy
    fi
else
    echo -e "${GREEN}${ICON_KEY} OTP code for ${CYAN}${PHONE}${NC}: ${GREEN}${BOLD}${OTP_CODE}${NC}"
    if command -v pbcopy >/dev/null 2>&1; then
        echo -n "$OTP_CODE" | pbcopy
    fi
fi
