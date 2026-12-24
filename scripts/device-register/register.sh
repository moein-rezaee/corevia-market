#!/bin/bash

#===============================================================================
#  Sepidar Device Registration Script - NikPlus
#===============================================================================
#
#  This script registers a device with Sepidar:
#  1. Get JWT token (via verify-user or provided)
#  2. Send device serial to SepidarGateway
#  3. Receive and display the Sepidar token
#
#  Dependencies: verify-user/verify.sh (for auto-login)
#  Requires: SuperAdmin JWT token
#
#===============================================================================

set -e

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
VERIFY_SCRIPT="${SCRIPT_DIR}/../verify-user/verify.sh"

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
ICON_DEVICE="📟"
ICON_KEY="🔑"
ICON_SERVER="🖥️"
ICON_CHECK="✅"
ICON_ERROR="❌"
ICON_ROCKET="🚀"
ICON_WARN="⚠️"
ICON_TOKEN="🎫"
ICON_AUTH="🔐"

# ─────────────────────────────────────────────────────────────────────────────
# Default Settings
# ─────────────────────────────────────────────────────────────────────────────
DEFAULT_SERVER="198.51.100.155"
DEFAULT_GATEWAY_PORT="5090"
DEFAULT_IDENTITY_PORT="5270"
DEFAULT_PHONE="09150501658"
DEFAULT_SSH_USER="${REGISTER_DEVICE_SSH_USER:-leader}"
DEFAULT_SSH_KEY="${REGISTER_DEVICE_SSH_KEY:-${DEPLOY_SSH_KEY:-$HOME/.ssh/ar-online-shop-privatekey.pem}}"
DEFAULT_SSH_PASSWORD="${REGISTER_DEVICE_SSH_PASSWORD:-${SSH_PASSWORD:-}}"

# ─────────────────────────────────────────────────────────────────────────────
# Helper Functions
# ─────────────────────────────────────────────────────────────────────────────

print_header() {
    echo ""
    echo -e "${PURPLE}╔══════════════════════════════════════════════════════════════╗${NC}"
    echo -e "${PURPLE}║${NC}     ${ICON_ROCKET} ${BOLD}${WHITE}Sepidar Device Registration - NikPlus${NC}     ${PURPLE}║${NC}"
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

print_result_box() {
    local serial=$1
    local token=$2
    local message=$3
    
    echo ""
    echo -e "${GREEN}╔══════════════════════════════════════════════════════════════╗${NC}"
    echo -e "${GREEN}║${NC}              ${ICON_CHECK} ${BOLD}${WHITE}Registration Successful!${NC}              ${GREEN}║${NC}"
    echo -e "${GREEN}╠══════════════════════════════════════════════════════════════╣${NC}"
    echo -e "${GREEN}║${NC} ${ICON_DEVICE} ${CYAN}Device Serial:${NC} ${WHITE}${serial}${NC}"
    echo -e "${GREEN}╚══════════════════════════════════════════════════════════════╝${NC}"
}

print_token_info() {
    local token=$1
    local response=$2
    
    echo ""
    echo -e "${CYAN}╔══════════════════════════════════════════════════════════════╗${NC}"
    echo -e "${CYAN}║${NC} ${ICON_TOKEN} ${BOLD}${WHITE}Token Information${NC}"
    echo -e "${CYAN}╠══════════════════════════════════════════════════════════════╣${NC}"
    
    if [[ -n "$token" && "$token" != "null" ]]; then
        echo -e "${CYAN}║${NC} ${YELLOW}Token:${NC}"
        # Split long token into multiple lines
        local token_len=${#token}
        local i=0
        while [[ $i -lt $token_len ]]; do
            local chunk="${token:$i:55}"
            echo -e "${CYAN}║${NC}   ${GREEN}${chunk}${NC}"
            i=$((i + 55))
        done
        echo -e "${CYAN}║${NC}"
        echo -e "${CYAN}║${NC} ${YELLOW}Token Length:${NC} ${WHITE}${token_len} characters${NC}"
    else
        echo -e "${CYAN}║${NC} ${YELLOW}Full Response:${NC}"
        echo -e "${CYAN}║${NC}   ${WHITE}${response}${NC}"
    fi
    
    echo -e "${CYAN}╚══════════════════════════════════════════════════════════════╝${NC}"
    echo ""
}

print_error_box() {
    local serial=$1
    local error=$2
    local status=$3
    
    echo ""
    echo -e "${RED}╔══════════════════════════════════════════════════════════════╗${NC}"
    echo -e "${RED}║${NC}              ${ICON_ERROR} ${BOLD}${WHITE}Registration Failed!${NC}                  ${RED}║${NC}"
    echo -e "${RED}╠══════════════════════════════════════════════════════════════╣${NC}"
    echo -e "${RED}║${NC} ${ICON_DEVICE} ${CYAN}Device Serial:${NC} ${WHITE}${serial}${NC}"
    if [[ -n "$status" ]]; then
        echo -e "${RED}║${NC} ${CYAN}Status Code:${NC} ${WHITE}${status}${NC}"
    fi
    echo -e "${RED}╠══════════════════════════════════════════════════════════════╣${NC}"
    echo -e "${RED}║${NC} ${CYAN}Error:${NC} ${WHITE}${error}${NC}"
    echo -e "${RED}╚══════════════════════════════════════════════════════════════╝${NC}"
    echo ""
}

usage() {
    echo -e "${BOLD}Usage:${NC}"
    echo -e "  $0 <device_serial> [options]"
    echo ""
    echo -e "${BOLD}Authentication (one required):${NC}"
    echo -e "  ${CYAN}-t, --token${NC}       JWT access token (SuperAdmin)"
    echo -e "  ${CYAN}-P, --phone${NC}       Phone number to get token via verify-user"
    echo -e "  ${CYAN}-f, --token-file${NC}  Path to token JSON file"
    echo ""
    echo -e "${BOLD}Options:${NC}"
    echo -e "  ${CYAN}-s, --server${NC}      Server address (default: ${DEFAULT_SERVER})"
    echo -e "  ${CYAN}-p, --port${NC}        SepidarGateway port (default: ${DEFAULT_GATEWAY_PORT})"
    echo -e "  ${CYAN}-u, --ssh-user${NC}    SSH user for remote execution (default: ${DEFAULT_SSH_USER})"
    echo -e "  ${CYAN}-i, --identity-file${NC} SSH private key path (default: ${DEFAULT_SSH_KEY})"
    echo -e "  ${CYAN}-w, --ssh-password${NC} SSH password (optional)"
    echo -e "  ${CYAN}--force${NC}            Ignore cached success and register again"
    echo -e "  ${CYAN}-j, --json${NC}        Raw JSON output"
    echo -e "  ${CYAN}-v, --verbose${NC}     Show detailed output"
    echo -e "  ${CYAN}-h, --help${NC}        Show this help"
    echo ""
    echo -e "${BOLD}Examples:${NC}"
    echo -e "  ${GREEN}# With phone number (auto-login via verify-user)${NC}"
    echo -e "  $0 ABC123456 -P 09123456789"
    echo ""
    echo -e "  ${GREEN}# With existing token${NC}"
    echo -e "  $0 ABC123456 -t eyJhbGciOiJIUzI1NiIs..."
    echo ""
    echo -e "  ${GREEN}# With token file from verify-user${NC}"
    echo -e "  $0 ABC123456 -f /tmp/nikplus_token_09123456789.json"
    echo ""
    echo -e "${BOLD}Note:${NC}"
    echo -e "  Requires SuperAdmin role. Use verify-user with a SuperAdmin phone number."
    echo ""
    echo -e "${BOLD}Dependencies:${NC}"
    echo -e "  Uses verify-user/verify.sh for auto-login when -P is specified."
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

remote_curl_gateway() {
    local mode="$1"
    local token="$2"
    local serial="$3"
    local remote_cmd
    if [[ "$mode" == "health" ]]; then
        remote_cmd="curl -s -o /dev/null -w '%{http_code}' --max-time 10 'http://127.0.0.1:${GATEWAY_PORT}/' 2>/dev/null || echo 000"
    else
        remote_cmd="curl -s -w \"\\n%{http_code}\" --max-time 30 -X POST 'http://127.0.0.1:${GATEWAY_PORT}/gateway/v1/api/Devices/Register' -H 'Content-Type: application/json' -H 'Authorization: Bearer ${token}' -d '{\"serial\":\"${serial}\"}' 2>&1"
    fi

    if [[ -n "$SSH_PASSWORD" ]]; then
        if ! command -v expect >/dev/null 2>&1; then
            return 97
        fi
        export REGISTER_SSH_TARGET="${SSH_USER}@${SERVER}"
        export REGISTER_REMOTE_CMD="${remote_cmd}"
        export REGISTER_SSH_PASSWORD_RUNTIME="${SSH_PASSWORD}"
        expect <<EOF 2>&1
log_user 0
set timeout 30
spawn ssh \
    -o ConnectTimeout=10 \
    -o LogLevel=ERROR \
    -o StrictHostKeyChecking=no \
    -o UserKnownHostsFile=/dev/null \
    \$env(REGISTER_SSH_TARGET) \$env(REGISTER_REMOTE_CMD)
expect {
    -re "(?i)password:" { send -- "\$env(REGISTER_SSH_PASSWORD_RUNTIME)\r"; exp_continue }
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

SERIAL=""
SERVER="$DEFAULT_SERVER"
GATEWAY_PORT="$DEFAULT_GATEWAY_PORT"
IDENTITY_PORT="$DEFAULT_IDENTITY_PORT"
JSON_OUTPUT=false
VERBOSE=false
FORCE=false
TOKEN=""
PHONE="$DEFAULT_PHONE"
TOKEN_FILE=""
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
            GATEWAY_PORT="$2"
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
        -t|--token)
            TOKEN="$2"
            shift 2
            ;;
        -P|--phone)
            PHONE="$2"
            shift 2
            ;;
        -f|--token-file)
            TOKEN_FILE="$2"
            shift 2
            ;;
        --force)
            FORCE=true
            shift
            ;;
        -j|--json)
            JSON_OUTPUT=true
            shift
            ;;
        -v|--verbose)
            VERBOSE=true
            shift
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
            if [[ -z "$SERIAL" ]]; then
                SERIAL="$1"
            fi
            shift
            ;;
    esac
done

# ─────────────────────────────────────────────────────────────────────────────
# Validation
# ─────────────────────────────────────────────────────────────────────────────

# If no serial provided, prompt for it
if [[ -z "$SERIAL" ]]; then
    if [[ "$JSON_OUTPUT" == false ]]; then
        print_header
        echo -e "${CYAN}${ICON_DEVICE} Enter device serial number:${NC}"
        read -r SERIAL
        echo ""
        
        if [[ -z "$SERIAL" ]]; then
            print_error "Device serial is required!"
            exit 1
        fi
    else
        echo '{"error": "Device serial is required"}'
        exit 1
    fi
fi

# Check serial length (minimum 3 characters)
if [[ ${#SERIAL} -lt 3 ]]; then
    if [[ "$JSON_OUTPUT" == false ]]; then
        print_error "Device serial must be at least 3 characters!"
    else
        echo '{"error": "Device serial must be at least 3 characters"}'
    fi
    exit 1
fi

RESULT_FILE="/tmp/sepidar_device_${SERIAL}.json"

if [[ -f "$RESULT_FILE" && "$FORCE" == false ]]; then
    if [[ "$JSON_OUTPUT" == false ]]; then
        print_header
        print_success "Device already registered. Returning cached result."
        print_info "Use --force to register again."
        echo ""
    fi
    cat "$RESULT_FILE"
    exit 0
fi

# Check curl availability
if ! command -v curl &> /dev/null; then
    print_error "curl is not installed!"
    exit 1
fi

# Check jq availability for JSON processing (optional)
HAS_JQ=false
if command -v jq &> /dev/null; then
    HAS_JQ=true
fi

build_ssh_opts

# ─────────────────────────────────────────────────────────────────────────────
# Token Acquisition
# ─────────────────────────────────────────────────────────────────────────────

TOTAL_STEPS=3

if [[ -z "$TOKEN" ]]; then
    # Try to get token from file
    if [[ -n "$TOKEN_FILE" ]]; then
        if [[ ! -f "$TOKEN_FILE" ]]; then
            print_error "Token file not found: $TOKEN_FILE"
            exit 1
        fi
        if [[ "$HAS_JQ" == true ]]; then
            TOKEN=$(jq -r '.accessToken // empty' "$TOKEN_FILE" 2>/dev/null)
        else
            TOKEN=$(grep -oP '"accessToken"\s*:\s*"\K[^"]+' "$TOKEN_FILE" 2>/dev/null || echo "")
        fi
        if [[ -z "$TOKEN" ]]; then
            print_error "Could not extract accessToken from file!"
            exit 1
        fi
    # Try to get token via phone number using verify-user
    elif [[ -n "$PHONE" ]]; then
        TOTAL_STEPS=4
        
        if [[ "$JSON_OUTPUT" == false ]]; then
            print_header
            print_info "Device Serial: ${BOLD}${SERIAL}${NC}"
            print_info "Server: ${BOLD}http://${SERVER}:${GATEWAY_PORT}${NC}"
            echo ""
            print_step "1" "$TOTAL_STEPS" "$ICON_AUTH" "Getting JWT token via verify-user..."
        fi
        
        if [[ ! -x "$VERIFY_SCRIPT" ]]; then
            print_error "verify-user script not found or not executable!"
            print_info "Expected at: $VERIFY_SCRIPT"
            exit 1
        fi
        
        # Run verify-user and capture token (avoid set -e aborting the script)
        set +e
        VERIFY_OUTPUT=$("$VERIFY_SCRIPT" "$PHONE" -s "$SERVER" -p "$IDENTITY_PORT" --json \
            -u "$SSH_USER" -i "$SSH_KEY" -w "$SSH_PASSWORD" 2>&1)
        VERIFY_EXIT=$?
        set -e
        
        if [[ $VERIFY_EXIT -ne 0 ]]; then
            if [[ "$JSON_OUTPUT" == false ]]; then
                print_error "Failed to get token via verify-user!"
                echo -e "${RED}Output: ${VERIFY_OUTPUT}${NC}"
            else
                echo '{"error": "Failed to get token", "details": "'"$VERIFY_OUTPUT"'"}'
            fi
            exit 1
        fi
        
        if [[ "$HAS_JQ" == true ]]; then
            TOKEN=$(echo "$VERIFY_OUTPUT" | jq -r '.accessToken // empty' 2>/dev/null)
        else
            TOKEN=$(echo "$VERIFY_OUTPUT" | grep -oP '"accessToken"\s*:\s*"\K[^"]+' 2>/dev/null || echo "")
        fi
        
        if [[ -z "$TOKEN" ]]; then
            print_error "Could not extract accessToken from verify-user output!"
            exit 1
        fi
        
        if [[ "$JSON_OUTPUT" == false ]]; then
            print_success "JWT token obtained"
        fi
    else
        print_error "Authentication required! Use -t, -P, or -f option."
        echo ""
        usage
        exit 1
    fi
fi

# ─────────────────────────────────────────────────────────────────────────────
# Registration Process
# ─────────────────────────────────────────────────────────────────────────────

GATEWAY_URL="http://${SERVER}:${GATEWAY_PORT}"
REGISTER_ENDPOINT="${GATEWAY_URL}/gateway/v1/api/Devices/Register"

# Adjust step numbers based on whether we got token via phone
if [[ -n "$PHONE" ]]; then
    STEP_OFFSET=1
else
    STEP_OFFSET=0
    if [[ "$JSON_OUTPUT" == false ]]; then
        print_header
        print_info "Device Serial: ${BOLD}${SERIAL}${NC}"
        print_info "Server: ${BOLD}${GATEWAY_URL}${NC}"
        echo ""
    fi
fi

# Step: Check server connectivity
CURRENT_STEP=$((1 + STEP_OFFSET))
if [[ "$JSON_OUTPUT" == false ]]; then
    print_step "$CURRENT_STEP" "$TOTAL_STEPS" "$ICON_SERVER" "Checking connection to SepidarGateway..."
fi

if is_local_ip_target "$SERVER"; then
    HEALTH_CHECK=$(curl -s -o /dev/null -w "%{http_code}" --max-time 10 "${GATEWAY_URL}/" 2>/dev/null || echo "000")
else
    HEALTH_CHECK=$(remote_curl_gateway "health" "" "" 2>/dev/null || echo "000")
fi

if [[ "$HEALTH_CHECK" == "000" ]]; then
    if [[ "$JSON_OUTPUT" == false ]]; then
        print_error "Cannot connect to SepidarGateway server!"
        print_info "Address: ${GATEWAY_URL}"
    else
        echo '{"error": "Cannot connect to SepidarGateway server", "server": "'"${GATEWAY_URL}"'"}'
    fi
    exit 1
fi

if [[ "$JSON_OUTPUT" == false ]]; then
    if [[ "$HEALTH_CHECK" == "200" ]]; then
        print_success "Server connection established"
    else
        print_warning "Server responded (code: ${HEALTH_CHECK})"
    fi
fi

# Step: Send registration request
CURRENT_STEP=$((2 + STEP_OFFSET))
if [[ "$JSON_OUTPUT" == false ]]; then
    print_step "$CURRENT_STEP" "$TOTAL_STEPS" "$ICON_DEVICE" "Sending device registration request..."
fi

if [[ "$VERBOSE" == true && "$JSON_OUTPUT" == false ]]; then
    print_info "Endpoint: ${REGISTER_ENDPOINT}"
    print_info "Body: {\"serial\": \"${SERIAL}\"}"
    print_info "Token: ${TOKEN:0:30}..."
fi

# Send request with JWT token
if is_local_ip_target "$SERVER"; then
    HTTP_RESPONSE=$(curl -s -w "\n%{http_code}" --max-time 30 \
        -X POST "${REGISTER_ENDPOINT}" \
        -H "Content-Type: application/json" \
        -H "Authorization: Bearer ${TOKEN}" \
        -d "{\"serial\": \"${SERIAL}\"}" 2>&1)
else
    HTTP_RESPONSE=$(remote_curl_gateway "register" "$TOKEN" "$SERIAL" 2>&1)
fi

# Separate body and status code
HTTP_BODY=$(echo "$HTTP_RESPONSE" | sed '$d')
HTTP_STATUS=$(echo "$HTTP_RESPONSE" | tail -n 1)

if [[ "$VERBOSE" == true && "$JSON_OUTPUT" == false ]]; then
    print_info "HTTP Status: ${HTTP_STATUS}"
    print_info "Response: ${HTTP_BODY}"
fi

# Check result
if [[ "$HTTP_STATUS" == "200" || "$HTTP_STATUS" == "201" ]]; then
    # Success
    # Persist successful response in both JSON and non-JSON modes so repeated
    # runs for same serial stay idempotent unless --force is used.
    echo "$HTTP_BODY" > "$RESULT_FILE"

    if [[ "$JSON_OUTPUT" == true ]]; then
        echo "$HTTP_BODY"
    else
        # Extract token from response
        SEPIDAR_TOKEN=""
        if [[ "$HAS_JQ" == true ]]; then
            SEPIDAR_TOKEN=$(echo "$HTTP_BODY" | jq -r '.token // .Token // .accessToken // .AccessToken // empty' 2>/dev/null)
        else
            # Simple extraction with grep
            SEPIDAR_TOKEN=$(echo "$HTTP_BODY" | grep -oP '"[tT]oken"\s*:\s*"\K[^"]+' 2>/dev/null || echo "")
        fi

        print_result_box "$SERIAL" "$SEPIDAR_TOKEN"
        print_token_info "$SEPIDAR_TOKEN" "$HTTP_BODY"
        print_info "Result saved to file: ${RESULT_FILE}"
    fi
    exit 0
else
    # Error
    if [[ "$JSON_OUTPUT" == true ]]; then
        echo "$HTTP_BODY"
        exit 1
    else
        # Extract error message
        ERROR_MSG="$HTTP_BODY"
        if [[ "$HAS_JQ" == true ]]; then
            PARSED_ERROR=$(echo "$HTTP_BODY" | jq -r '.error // .Error // .message // .Message // .title // .Title // empty' 2>/dev/null)
            if [[ -n "$PARSED_ERROR" ]]; then
                ERROR_MSG="$PARSED_ERROR"
            fi
        fi
        
        print_error_box "$SERIAL" "$ERROR_MSG" "$HTTP_STATUS"
        
        # If upstream reports "already registered", treat this as idempotent
        # success and create cache marker to avoid re-registering this serial.
        ALREADY_REGISTERED=false
        if [[ "$HTTP_STATUS" == "400" ]]; then
            if [[ "$HAS_JQ" == true ]]; then
                ERR_CODE=$(echo "$HTTP_BODY" | jq -r '.code // .Code // empty' 2>/dev/null)
                ERR_MSG_RAW=$(echo "$HTTP_BODY" | jq -r '.message // .Message // .error // .Error // empty' 2>/dev/null)
            else
                ERR_CODE=$(echo "$HTTP_BODY" | grep -oP '"[cC]ode"\s*:\s*"?\K[0-9]+' 2>/dev/null || echo "")
                ERR_MSG_RAW="$ERROR_MSG"
            fi

            if [[ "$ERR_CODE" == "10008101" ]] || echo "$ERR_MSG_RAW" | grep -Eqi 'already.*register|قبلاً.*رجیستر|از قبل.*رجیستر'; then
                ALREADY_REGISTERED=true
            fi
        fi

        if [[ "$ALREADY_REGISTERED" == true ]]; then
            CACHE_BODY='{"status":"already_registered","serial":"'"${SERIAL}"'","source":"upstream-400","upstream":'"${HTTP_BODY}"'}'
            echo "$CACHE_BODY" > "$RESULT_FILE"
            print_success "Device is already registered upstream. Marked as successful cache."
            print_info "Result saved to file: ${RESULT_FILE}"
            exit 0
        fi

        # Error code guide
        case "$HTTP_STATUS" in
            400)
                print_info "Code 400: Invalid input or device already registered"
                ;;
            401)
                print_info "Code 401: Invalid or expired token"
                print_info "Make sure you're using a SuperAdmin account"
                ;;
            403)
                print_info "Code 403: Insufficient permissions (SuperAdmin required)"
                ;;
            404)
                print_info "Code 404: API endpoint not found"
                ;;
            412)
                print_info "Code 412: Device and Sepidar version mismatch"
                ;;
            500)
                print_info "Code 500: Internal server error"
                ;;
            502|503|504)
                print_info "Code ${HTTP_STATUS}: Connection problem with Sepidar"
                ;;
        esac
        exit 1
    fi
fi
