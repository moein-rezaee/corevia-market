#!/bin/bash

#===============================================================================
#  Refresh Token Script - NikPlus
#===============================================================================
#
#  This script refreshes the access/refresh token using a valid refresh token.
#
#  Usage: ./refresh-token.sh <refresh_token> [options]
#
#  Dependencies: curl, python3
#===============================================================================

set -e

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

ICON_KEY="🔑"
ICON_LOCK="🔒"
ICON_CHECK="✅"
ICON_ERROR="❌"
ICON_ROCKET="🚀"
ICON_WARN="⚠️"

# ─────────────────────────────────────────────────────────────────────────────
# Default Settings
# ─────────────────────────────────────────────────────────────────────────────
DEFAULT_SERVER="198.51.100.155"
DEFAULT_IDENTITY_PORT="5270"

# ─────────────────────────────────────────────────────────────────────────────
# Helper Functions
# ─────────────────────────────────────────────────────────────────────────────
print_header() {
    echo ""
    echo -e "${PURPLE}╔══════════════════════════════════════════════════════════════╗${NC}"
    echo -e "${PURPLE}║${NC}     ${ICON_ROCKET} ${BOLD}${WHITE}Refresh Token System - NikPlus${NC}      ${PURPLE}║${NC}"
    echo -e "${PURPLE}╚══════════════════════════════════════════════════════════════╝${NC}"
    echo ""
}

print_success() {
    echo -e "${GREEN}${ICON_CHECK} $1${NC}"
}

print_error() {
    echo -e "${RED}${ICON_ERROR} $1${NC}"
}

print_info() {
    echo -e "${BLUE}ℹ️  $1${NC}"
}

print_token_box() {
    local access_token=$1
    local refresh_token=$2
    echo ""
    echo -e "${GREEN}╔══════════════════════════════════════════════════════════════╗${NC}"
    echo -e "${GREEN}║${NC}         ${ICON_CHECK} ${BOLD}${WHITE}Token Refreshed Successfully!${NC}         ${GREEN}║${NC}"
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
    echo -e "  $0 <refresh_token> [options]"
    echo ""
    echo -e "${BOLD}Options:${NC}"
    echo -e "  ${CYAN}-s, --server${NC}      Server address (default: ${DEFAULT_SERVER})"
    echo -e "  ${CYAN}-p, --port${NC}        Identity service port (default: ${DEFAULT_IDENTITY_PORT})"
    echo -e "  ${CYAN}-j, --json${NC}        Raw JSON output"
    echo -e "  ${CYAN}-h, --help${NC}        Show this help"
    echo ""
    echo -e "${BOLD}Examples:${NC}"
    echo -e "  $0 eyJhbGciOi..."
    echo -e "  $0 eyJhbGciOi... --json"
    echo -e "  $0 eyJhbGciOi... -s 192.0.2.100 -p 5270"
    echo ""
}

# ─────────────────────────────────────────────────────────────────────────────
# Argument Parsing
# ─────────────────────────────────────────────────────────────────────────────
REFRESH_TOKEN=""
SERVER="$DEFAULT_SERVER"
IDENTITY_PORT="$DEFAULT_IDENTITY_PORT"
JSON_OUTPUT=false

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
        -h|--help)
            usage
            exit 0
            ;;
        *)
            if [[ -z "$REFRESH_TOKEN" ]]; then
                REFRESH_TOKEN="$1"
            fi
            shift
            ;;
    esac
done

# ─────────────────────────────────────────────────────────────────────────────
# Validation
# ─────────────────────────────────────────────────────────────────────────────
if [[ -z "$REFRESH_TOKEN" ]]; then
    print_header
    print_error "Refresh token is required!"
    usage
    exit 1
fi

# ─────────────────────────────────────────────────────────────────────────────
# Refresh Process
# ─────────────────────────────────────────────────────────────────────────────
print_header
print_info "Server: ${BOLD}${SERVER}:${IDENTITY_PORT}${NC}"

RESPONSE=$(curl -s -X POST "http://${SERVER}:${IDENTITY_PORT}/v1/api/Identity/Refresh" \
    -H "Content-Type: application/json" \
    -d "{\"refreshToken\": \"${REFRESH_TOKEN}\"}")

if echo "$RESPONSE" | grep -q '"accessToken"'; then
    if [[ "$JSON_OUTPUT" == true ]]; then
        echo "$RESPONSE"
    else
        ACCESS_TOKEN=$(echo "$RESPONSE" | python3 -c "import sys, json; print(json.load(sys.stdin)['accessToken'])")
        REFRESH_TOKEN_NEW=$(echo "$RESPONSE" | python3 -c "import sys, json; print(json.load(sys.stdin)['refreshToken'])")
        print_token_box "$ACCESS_TOKEN" "$REFRESH_TOKEN_NEW"
        # Save to temp file
        TOKEN_FILE="/tmp/nikplus_token_refresh.json"
        echo "$RESPONSE" > "$TOKEN_FILE"
        print_info "Token saved to file: ${TOKEN_FILE}"
    fi
else
    if [[ "$JSON_OUTPUT" == true ]]; then
        echo "$RESPONSE"
        exit 1
    else
        print_error "Error refreshing token!"
        echo -e "${RED}Server response: ${RESPONSE}${NC}"
        exit 1
    fi
fi
