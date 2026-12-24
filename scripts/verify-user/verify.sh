#!/bin/bash

#===============================================================================
#  User Verification Script - NikPlus
#===============================================================================
#
#  This script automates the OTP login process:
#  1. Send OTP code to phone number
#  2. Read OTP code via otp-reader script
#  3. Verify code and get token
#
#  Dependencies: otp-reader/read.sh
#
#===============================================================================

set -e

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
OTP_READER="${SCRIPT_DIR}/../otp-reader/read.sh"

# ─────────────────────────────────────────────────────────────────────────────
# Colors and Icons
# ─────────────────────────────────────────────────────────────────────────────
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
PURPLE='\033[0;35m'
CYAN='\033[0;36m'
WHITE='\033[1;37m'
NC='\033[0m'
BOLD='\033[1m'

# Icons
ICON_PHONE="📱"
ICON_KEY="🔑"
ICON_LOCK="🔒"
ICON_UNLOCK="🔓"
ICON_CHECK="✅"
ICON_ERROR="❌"
ICON_ROCKET="🚀"
ICON_CLOCK="⏱️"
ICON_WARN="⚠️"

# ─────────────────────────────────────────────────────────────────────────────
# Default Settings
# ─────────────────────────────────────────────────────────────────────────────
DEFAULT_SERVER="198.51.100.155"
DEFAULT_IDENTITY_PORT="5270"
DEFAULT_MAX_VERIFY_ATTEMPTS="${VERIFY_USER_MAX_ATTEMPTS:-3}"
DEFAULT_SSH_USER="${VERIFY_USER_SSH_USER:-leader}"
DEFAULT_SSH_KEY="${VERIFY_USER_SSH_KEY:-${DEPLOY_SSH_KEY:-$HOME/.ssh/ar-online-shop-privatekey.pem}}"
DEFAULT_SSH_PASSWORD="${VERIFY_USER_SSH_PASSWORD:-${SSH_PASSWORD:-}}"

# ─────────────────────────────────────────────────────────────────────────────
# Helper Functions
# ─────────────────────────────────────────────────────────────────────────────

print_header() {
    echo ""
    echo -e "${PURPLE}╔══════════════════════════════════════════════════════════════╗${NC}"
    echo -e "${PURPLE}║${NC}       ${ICON_ROCKET} ${BOLD}${WHITE}User Verification System - NikPlus${NC}       ${PURPLE}║${NC}"
    echo -e "${PURPLE}╚══════════════════════════════════════════════════════════════╝${NC}"
    echo ""
}

print_step() {
    local step=$1
    local total=$2
    local icon=$3
    local message=$4
    echo -e "${CYAN}[${step}/${total}]${NC} ${icon} ${message}"
}

print_success() {
    echo -e "${GREEN}${ICON_CHECK} $1${NC}"
}

print_error() {
    echo -e "${RED}${ICON_ERROR} $1${NC}"
}

print_warning() {
    echo -e "${YELLOW}${ICON_WARN} $1${NC}"
}

print_info() {
    echo -e "${BLUE}ℹ️  $1${NC}"
}

print_token_box() {
    local access_token=$1
    local refresh_token=$2
    
    echo ""
    echo -e "${GREEN}╔══════════════════════════════════════════════════════════════╗${NC}"
    echo -e "${GREEN}║${NC}              ${ICON_CHECK} ${BOLD}${WHITE}Authentication Successful!${NC}              ${GREEN}║${NC}"
    echo -e "${GREEN}╠══════════════════════════════════════════════════════════════╣${NC}"
        echo -e "${GREEN}║${NC} ${ICON_KEY} ${CYAN}Access Token:${NC}"
        echo -e "${GREEN}║${NC} ${WHITE}${access_token}${NC}"
        # Copy access token to clipboard
        if command -v pbcopy >/dev/null 2>&1; then
            echo -n "$access_token" | pbcopy
            echo -e "${CYAN}Access token copied to clipboard!${NC}"
        fi
    echo -e "${GREEN}╠══════════════════════════════════════════════════════════════╣${NC}"
    echo -e "${GREEN}║${NC} ${ICON_LOCK} ${CYAN}Refresh Token:${NC}"
    echo -e "${GREEN}║${NC} ${WHITE}${refresh_token}${NC}"
    echo -e "${GREEN}╚══════════════════════════════════════════════════════════════╝${NC}"
    echo ""
}

usage() {
    echo -e "${BOLD}Usage:${NC}"
    echo -e "  $0 <phone_number> [options]"
    echo ""
    echo -e "${BOLD}Options:${NC}"
    echo -e "  ${CYAN}-s, --server${NC}      Server address (default: ${DEFAULT_SERVER})"
    echo -e "  ${CYAN}-p, --port${NC}        Identity service port (default: ${DEFAULT_IDENTITY_PORT})"
    echo -e "  ${CYAN}--max-attempts${NC}    Max OTP send/read/verify retries (default: ${DEFAULT_MAX_VERIFY_ATTEMPTS})"
    echo -e "  ${CYAN}-u, --ssh-user${NC}    SSH user for remote execution (default: ${DEFAULT_SSH_USER})"
    echo -e "  ${CYAN}-i, --identity-file${NC} SSH private key path (default: ${DEFAULT_SSH_KEY})"
    echo -e "  ${CYAN}-w, --ssh-password${NC} SSH password (optional)"
    echo -e "  ${CYAN}-j, --json${NC}        Raw JSON output"
    echo -e "  ${CYAN}-h, --help${NC}        Show this help"
    echo ""
    echo -e "${BOLD}Examples:${NC}"
    echo -e "  $0 09123456789"
    echo -e "  $0 09123456789 --json"
    echo -e "  $0 09123456789 -s 192.0.2.100 -p 5270"
    echo ""
    echo -e "${BOLD}Dependencies:${NC}"
    echo -e "  This script uses otp-reader/read.sh to get OTP codes from Redis."
    echo -e "  Optional env: OTP_READER_SERVER, OTP_READER_SSH_PASSWORD"
    echo ""
}

is_local_ip_target() {
    local target="$1"
    [[ "$target" == "127.0.0.1" || "$target" == "localhost" || "$target" == "::1" ]] && return 0

    if command -v hostname >/dev/null 2>&1; then
        if hostname -I 2>/dev/null | tr ' ' '\n' | grep -Fxq "$target"; then
            return 0
        fi
    fi

    if command -v ip >/dev/null 2>&1; then
        if ip -o -4 addr show scope global 2>/dev/null | awk '{print $4}' | cut -d/ -f1 | grep -Fxq "$target"; then
            return 0
        fi
    fi

    return 1
}

build_ssh_opts() {
    SSH_OPTS=(
        -o ConnectTimeout=10
        -o LogLevel=ERROR
        -o StrictHostKeyChecking=no
        -o UserKnownHostsFile=/dev/null
    )
    if [[ -n "$SSH_KEY" ]]; then
        local expanded="${SSH_KEY/#\~/$HOME}"
        if [[ -f "$expanded" ]]; then
            SSH_OPTS+=(-i "$expanded")
        fi
    fi
}

remote_http_call() {
    local endpoint_path="$1"
    local payload_json="$2"
    local target_url="http://127.0.0.1:${IDENTITY_PORT}${endpoint_path}"
    local remote_cmd="curl -sS -m 20 -X POST '${target_url}' -H 'Content-Type: application/json' -d '${payload_json}' -w \$'\\n__HTTP_CODE__:%{http_code}'"

    if [[ -n "$SSH_PASSWORD" ]]; then
        if ! command -v expect >/dev/null 2>&1; then
            echo "EXPECT_MISSING"
            return 97
        fi
        export VERIFY_USER_SSH_TARGET="${SSH_USER}@${SERVER}"
        export VERIFY_USER_REMOTE_CMD="${remote_cmd}"
        export VERIFY_USER_SSH_PASSWORD_RUNTIME="${SSH_PASSWORD}"
        expect <<EOF 2>&1
log_user 0
set timeout 30
spawn ssh \
    -o ConnectTimeout=10 \
    -o LogLevel=ERROR \
    -o StrictHostKeyChecking=no \
    -o UserKnownHostsFile=/dev/null \
    \$env(VERIFY_USER_SSH_TARGET) \$env(VERIFY_USER_REMOTE_CMD)
expect {
    -re "(?i)password:" { send -- "\$env(VERIFY_USER_SSH_PASSWORD_RUNTIME)\r"; exp_continue }
    eof
}
catch wait result
set exit_status [lindex \$result 3]
puts -nonewline \$expect_out(buffer)
exit \$exit_status
EOF
    else
        ssh "${SSH_OPTS[@]}" "${SSH_USER}@${SERVER}" "$remote_cmd"
    fi
}

# ─────────────────────────────────────────────────────────────────────────────
# Argument Parsing
# ─────────────────────────────────────────────────────────────────────────────

PHONE=""
SERVER="$DEFAULT_SERVER"
IDENTITY_PORT="$DEFAULT_IDENTITY_PORT"
JSON_OUTPUT=false
MAX_VERIFY_ATTEMPTS="$DEFAULT_MAX_VERIFY_ATTEMPTS"
SSH_USER="$DEFAULT_SSH_USER"
SSH_KEY="$DEFAULT_SSH_KEY"
SSH_PASSWORD="$DEFAULT_SSH_PASSWORD"

while [[ $# -gt 0 ]]; do
    case $1 in
        -s|--server)
            SERVER="$2"
            shift 2
            ;;
        -p|--port)
            IDENTITY_PORT="$2"
            shift 2
            ;;
        -j|--json)
            JSON_OUTPUT=true
            shift
            ;;
        --max-attempts)
            MAX_VERIFY_ATTEMPTS="$2"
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
        -h|--help)
            usage
            exit 0
            ;;
        -*)
            print_error "Invalid option: $1"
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

# ─────────────────────────────────────────────────────────────────────────────
# Validation
# ─────────────────────────────────────────────────────────────────────────────

if [[ -z "$PHONE" ]]; then
    if [[ "$JSON_OUTPUT" == false ]]; then
        print_header
        print_error "Phone number is required!"
        echo ""
    fi
    usage
    exit 1
fi

# Validate phone number format
if [[ ! "$PHONE" =~ ^09[0-9]{9}$ ]]; then
    print_error "Invalid phone number format! (example: 09123456789)"
    exit 1
fi

# Check otp-reader script exists
if [[ ! -x "$OTP_READER" ]]; then
    print_error "otp-reader script not found or not executable!"
    print_info "Expected at: $OTP_READER"
    exit 1
fi

if [[ ! "$MAX_VERIFY_ATTEMPTS" =~ ^[1-9][0-9]*$ ]]; then
    print_error "Invalid --max-attempts value: ${MAX_VERIFY_ATTEMPTS}"
    exit 1
fi

build_ssh_opts

# ─────────────────────────────────────────────────────────────────────────────
# OTP Process
# ─────────────────────────────────────────────────────────────────────────────

if [[ "$JSON_OUTPUT" == false ]]; then
    print_header
    print_info "Phone Number: ${BOLD}${PHONE}${NC}"
    print_info "Server: ${BOLD}${SERVER}:${IDENTITY_PORT}${NC}"
    echo ""
fi

LAST_ERROR=""
FINAL_RESPONSE=""

for ATTEMPT in $(seq 1 "$MAX_VERIFY_ATTEMPTS"); do
    if [[ "$JSON_OUTPUT" == false ]]; then
        print_step "1" "3" "$ICON_PHONE" "Sending OTP code... (attempt ${ATTEMPT}/${MAX_VERIFY_ATTEMPTS})"
    fi

    set +e
    if is_local_ip_target "$SERVER"; then
        SEND_RAW=$(curl -sS -m 20 -X POST "http://${SERVER}:${IDENTITY_PORT}/v1/api/Identity/Send" \
            -H "Content-Type: application/json" \
            -d "{\"phoneNumber\": \"${PHONE}\"}" \
            -w $'\n__HTTP_CODE__:%{http_code}' 2>&1)
        SEND_EXIT=$?
    else
        SEND_RAW=$(remote_http_call "/v1/api/Identity/Send" "{\"phoneNumber\":\"${PHONE}\"}" 2>&1)
        SEND_EXIT=$?
    fi
    set -e

    if [[ $SEND_EXIT -ne 0 ]]; then
        LAST_ERROR="Error sending OTP: ${SEND_RAW}"
        if [[ "$ATTEMPT" -lt "$MAX_VERIFY_ATTEMPTS" ]]; then
            [[ "$JSON_OUTPUT" == false ]] && print_warning "${LAST_ERROR} - retrying..."
            sleep 1
            continue
        fi
        print_error "$LAST_ERROR"
        exit 1
    fi

    SEND_HTTP_CODE="${SEND_RAW##*$'\n'__HTTP_CODE__:}"
    SEND_RESPONSE="${SEND_RAW%$'\n'__HTTP_CODE__:*}"
    if [[ ! "$SEND_HTTP_CODE" =~ ^2 ]]; then
        LAST_ERROR="Send OTP failed (HTTP ${SEND_HTTP_CODE}): ${SEND_RESPONSE}"
        if [[ "$ATTEMPT" -lt "$MAX_VERIFY_ATTEMPTS" ]]; then
            [[ "$JSON_OUTPUT" == false ]] && print_warning "${LAST_ERROR} - retrying..."
            sleep 1
            continue
        fi
        print_error "$LAST_ERROR"
        exit 1
    fi

    if [[ "$JSON_OUTPUT" == false ]]; then
        print_success "OTP code sent"
        print_step "2" "3" "$ICON_UNLOCK" "Reading OTP code via otp-reader..."
    fi

    sleep 1
    set +e
    OTP_READER_SERVER_VALUE="${OTP_READER_SERVER:-$SERVER}"
    if [[ "$OTP_READER_SERVER_VALUE" == "$SERVER" ]] && is_local_ip_target "$SERVER"; then
        OTP_READER_SERVER_VALUE="127.0.0.1"
    fi

    OTP_OUTPUT=$(OTP_READER_SSH_PASSWORD="${OTP_READER_SSH_PASSWORD:-${SSH_PASSWORD:-}}" \
        "$OTP_READER" "$PHONE" -s "$OTP_READER_SERVER_VALUE" -u "$SSH_USER" -i "$SSH_KEY" --quiet 2>&1)
    OTP_EXIT=$?
    set -e

    OTP_CODE="$(echo "$OTP_OUTPUT" | tr -d '\r\n' | xargs)"
    if [[ $OTP_EXIT -ne 0 || -z "$OTP_CODE" || ! "$OTP_CODE" =~ ^[0-9]{4,8}$ ]]; then
        LAST_ERROR="Failed to read valid OTP code (output: ${OTP_OUTPUT})"
        if [[ "$ATTEMPT" -lt "$MAX_VERIFY_ATTEMPTS" ]]; then
            [[ "$JSON_OUTPUT" == false ]] && print_warning "${LAST_ERROR} - requesting a new OTP..."
            sleep 1
            continue
        fi
        print_error "Failed to read OTP code!"
        print_info "otp-reader output: ${OTP_OUTPUT}"
        exit 1
    fi

    if [[ "$JSON_OUTPUT" == false ]]; then
        print_success "OTP Code: ${BOLD}${OTP_CODE}${NC}"
        print_step "3" "3" "$ICON_KEY" "Verifying code and getting token..."
    fi

    set +e
    if is_local_ip_target "$SERVER"; then
        VERIFY_RAW=$(curl -sS -m 20 -X POST "http://${SERVER}:${IDENTITY_PORT}/v1/api/Identity/Verify" \
            -H "Content-Type: application/json" \
            -d "{\"phoneNumber\": \"${PHONE}\", \"code\": \"${OTP_CODE}\"}" \
            -w $'\n__HTTP_CODE__:%{http_code}' 2>&1)
        VERIFY_EXIT=$?
    else
        VERIFY_RAW=$(remote_http_call "/v1/api/Identity/Verify" "{\"phoneNumber\":\"${PHONE}\",\"code\":\"${OTP_CODE}\"}" 2>&1)
        VERIFY_EXIT=$?
    fi
    set -e

    if [[ $VERIFY_EXIT -ne 0 ]]; then
        LAST_ERROR="Error verifying OTP code: ${VERIFY_RAW}"
        if [[ "$ATTEMPT" -lt "$MAX_VERIFY_ATTEMPTS" ]]; then
            [[ "$JSON_OUTPUT" == false ]] && print_warning "${LAST_ERROR} - retrying with a new OTP..."
            sleep 1
            continue
        fi
        if [[ "$JSON_OUTPUT" == true ]]; then
            echo "{\"error\":\"Error verifying OTP code\",\"details\":\"${VERIFY_RAW}\"}"
        else
            print_error "Error verifying OTP code!"
            echo -e "${RED}Server response: ${VERIFY_RAW}${NC}"
        fi
        exit 1
    fi

    VERIFY_HTTP_CODE="${VERIFY_RAW##*$'\n'__HTTP_CODE__:}"
    VERIFY_RESPONSE="${VERIFY_RAW%$'\n'__HTTP_CODE__:*}"
    FINAL_RESPONSE="$VERIFY_RESPONSE"

    if echo "$VERIFY_RESPONSE" | grep -q '"accessToken"'; then
        break
    fi

    if [[ "$VERIFY_HTTP_CODE" =~ ^5 ]] || echo "$VERIFY_RESPONSE" | grep -q '"errorCode":"server_error"'; then
        LAST_ERROR="Identity/Verify temporary failure (HTTP ${VERIFY_HTTP_CODE}): ${VERIFY_RESPONSE}"
        if [[ "$ATTEMPT" -lt "$MAX_VERIFY_ATTEMPTS" ]]; then
            [[ "$JSON_OUTPUT" == false ]] && print_warning "${LAST_ERROR} - retrying with a new OTP..."
            sleep 1
            continue
        fi
    fi

    LAST_ERROR="Error verifying OTP code (HTTP ${VERIFY_HTTP_CODE}): ${VERIFY_RESPONSE}"
    break
done

# Check success
if echo "$FINAL_RESPONSE" | grep -q '"accessToken"'; then
    if [[ "$JSON_OUTPUT" == true ]]; then
        echo "$FINAL_RESPONSE"
    else
        ACCESS_TOKEN=$(echo "$FINAL_RESPONSE" | python3 -c "import sys, json; print(json.load(sys.stdin)['accessToken'])")
        REFRESH_TOKEN=$(echo "$FINAL_RESPONSE" | python3 -c "import sys, json; print(json.load(sys.stdin)['refreshToken'])")
        print_token_box "$ACCESS_TOKEN" "$REFRESH_TOKEN"

        TOKEN_FILE="/tmp/nikplus_token_${PHONE}.json"
        echo "$FINAL_RESPONSE" > "$TOKEN_FILE"
        print_info "Token saved to file: ${TOKEN_FILE}"
    fi
else
    if [[ "$JSON_OUTPUT" == true ]]; then
        if [[ -n "$FINAL_RESPONSE" ]]; then
            echo "$FINAL_RESPONSE"
        else
            echo "{\"error\":\"OTP verification failed\",\"details\":\"${LAST_ERROR}\"}"
        fi
    else
        print_error "Error verifying OTP code!"
        if [[ -n "$LAST_ERROR" ]]; then
            echo -e "${RED}${LAST_ERROR}${NC}"
        elif [[ -n "$FINAL_RESPONSE" ]]; then
            echo -e "${RED}Server response: ${FINAL_RESPONSE}${NC}"
        fi
    fi
    exit 1
fi
