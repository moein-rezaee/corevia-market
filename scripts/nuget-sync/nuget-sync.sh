#!/bin/bash
# ╔══════════════════════════════════════════════════════════════════════════════╗
# ║                     OnlineShop - NuGet Sync to Nexus                         ║
# ║                                                                              ║
# ║  Scan, restore, deduplicate and upload NuGet packages to Nexus              ║
# ║  Usage: ./nuget-sync.sh [options]                                           ║
# ╚══════════════════════════════════════════════════════════════════════════════╝

set -euo pipefail

# ═══════════════════════════════════════════════════════════════════════════════
# Configuration
# ═══════════════════════════════════════════════════════════════════════════════

SCRIPT_NAME="$(basename "$0")"
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_ROOT="${PROJECT_ROOT:-$(cd "$SCRIPT_DIR/../.." && pwd)}"

# Nexus Configuration
NEXUS_URL="${NEXUS_URL:-http://nexus.example.invalid:8081}"
NEXUS_HOSTED_REPO="${NEXUS_HOSTED_REPO:-nuget-hosted}"
NEXUS_PROXY_REPO="${NEXUS_PROXY_REPO:-nuget.org-proxy}"
NEXUS_GROUP_REPO="${NEXUS_GROUP_REPO:-nuget-group}"
NEXUS_PROXY_REMOTE_URL="${NEXUS_PROXY_REMOTE_URL:-https://api.nuget.org/v3/index.json}"
NEXUS_REPO_URL="${NEXUS_REPO_URL:-}"
NEXUS_GROUP_URL="${NEXUS_GROUP_URL:-}"
NEXUS_CHECK_REPO="${NEXUS_CHECK_REPO:-}"
NEXUS_API_URL=""
NEXUS_USER="${NEXUS_USER:-}"
NEXUS_PASS="${NEXUS_PASS:-}"
NUGET_CACHE="${NUGET_CACHE:-$HOME/.nuget/packages}"

# ═══════════════════════════════════════════════════════════════════════════════
# Colors and Formatting
# ═══════════════════════════════════════════════════════════════════════════════

RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
MAGENTA='\033[0;35m'
CYAN='\033[0;36m'
WHITE='\033[1;37m'
GRAY='\033[0;90m'
NC='\033[0m'
BOLD='\033[1m'
DIM='\033[2m'

# Emojis
ROCKET="🚀"
CHECK="✅"
CROSS="❌"
WARN="⚠️"
CLOCK="🕐"
PACKAGE="📦"
GEAR="⚙️"
ARROW="➜"
STAR="⭐"
INFO="ℹ️"
UPLOAD="⬆️"
SCAN="🔍"
SYNC="🔄"
NEXUS="🗄️"
DOTNET="🔷"
CACHE="💾"

# Spinner characters
SPINNER_CHARS="⠋⠙⠹⠸⠼⠴⠦⠧⠇⠏"

# ═══════════════════════════════════════════════════════════════════════════════
# State Variables
# ═══════════════════════════════════════════════════════════════════════════════

TOTAL_START_TIME=0
DRY_RUN=false
VERBOSE=false
ASSUME_YES=false
SKIP_RESTORE=false
FORCE_UPLOAD=false
SHOW_PROGRESS=true
ENSURE_REPOS=true
ENSURE_ONLY=false

# Statistics
STAT_PROJECTS_SCANNED=0
STAT_TOTAL_REFERENCES=0
STAT_UNIQUE_PACKAGES=0
STAT_DUPLICATES_REMOVED=0
STAT_ALREADY_IN_NEXUS=0
STAT_MISSING_FROM_NEXUS=0
STAT_UPLOADED_SUCCESS=0
STAT_UPLOADED_FAILED=0
STAT_SKIPPED_NO_CACHE=0
TEMP_PACKAGES_FILE=""
TEMP_UNIQUE_FILE=""
TEMP_MISSING_FILE=""

# ═══════════════════════════════════════════════════════════════════════════════
# Helper Functions
# ═══════════════════════════════════════════════════════════════════════════════

print_header() {
  echo ""
  echo -e "${CYAN}╔══════════════════════════════════════════════════════════════════════════════╗${NC}"
  echo -e "${CYAN}║${NC}${WHITE}${BOLD}                     OnlineShop - NuGet Sync to Nexus                         ${NC}${CYAN}║${NC}"
  echo -e "${CYAN}╚══════════════════════════════════════════════════════════════════════════════╝${NC}"
  echo ""
}

print_config() {
  echo -e "${GEAR} ${BOLD}Configuration:${NC}"
  echo -e "   ${GRAY}├─${NC} Project Root:  ${YELLOW}${PROJECT_ROOT}${NC}"
  echo -e "   ${GRAY}├─${NC} Nexus Base:    ${YELLOW}${NEXUS_URL}${NC}"
  echo -e "   ${GRAY}├─${NC} Hosted Repo:   ${YELLOW}${NEXUS_HOSTED_REPO}${NC}"
  echo -e "   ${GRAY}├─${NC} Proxy Repo:    ${YELLOW}${NEXUS_PROXY_REPO}${NC}"
  echo -e "   ${GRAY}├─${NC} Group Repo:    ${YELLOW}${NEXUS_GROUP_REPO}${NC}"
  echo -e "   ${GRAY}├─${NC} Upload URL:    ${YELLOW}${NEXUS_REPO_URL}${NC}"
  echo -e "   ${GRAY}├─${NC} Resolve URL:   ${YELLOW}${NEXUS_GROUP_URL}${NC}"
  echo -e "   ${GRAY}├─${NC} Nexus User:    ${YELLOW}${NEXUS_USER}${NC}"
  echo -e "   ${GRAY}├─${NC} NuGet Cache:   ${YELLOW}${NUGET_CACHE}${NC}"
  if $ENSURE_ONLY; then
    echo -e "   ${GRAY}├─${NC} Ensure Repos:  ${GREEN}Enabled (ensure-only)${NC}"
  elif $ENSURE_REPOS; then
    echo -e "   ${GRAY}├─${NC} Ensure Repos:  ${GREEN}Enabled${NC}"
  else
    echo -e "   ${GRAY}├─${NC} Ensure Repos:  ${DIM}Disabled${NC}"
  fi
  if $SKIP_RESTORE; then
    echo -e "   ${GRAY}├─${NC} Restore:       ${DIM}Skipped${NC}"
  else
    echo -e "   ${GRAY}├─${NC} Restore:       ${GREEN}Enabled${NC}"
  fi
  if $DRY_RUN; then
    echo -e "   ${GRAY}└─${NC} Mode:          ${YELLOW}Dry-run${NC}"
  else
    echo -e "   ${GRAY}└─${NC} Mode:          ${GREEN}Live${NC}"
  fi
  echo ""
}

print_usage() {
  echo -e "${INFO} ${BOLD}Usage:${NC}"
  echo -e "   ${GREEN}./nuget-sync.sh${NC} [options]"
  echo ""
  echo -e "${BOLD}Options:${NC}"
  echo -e "   ${YELLOW}-h, --help${NC}              Show this help message"
  echo -e "   ${YELLOW}--nexus-url URL${NC}          Nexus base URL (e.g. http://host:8081)"
  echo -e "   ${YELLOW}-u, --url URL${NC}           Nexus hosted upload URL (override)"
  echo -e "   ${YELLOW}--group-url URL${NC}          Nexus group URL for restore/check (override)"
  echo -e "   ${YELLOW}--hosted-repo NAME${NC}       Hosted repository name (default: nuget-hosted)"
  echo -e "   ${YELLOW}--proxy-repo NAME${NC}        Proxy repository name (default: nuget.org-proxy)"
  echo -e "   ${YELLOW}--group-repo NAME${NC}        Group repository name (default: nuget-group)"
  echo -e "   ${YELLOW}--proxy-remote-url URL${NC}   Upstream URL for proxy repo"
  echo -e "   ${YELLOW}--check-repo NAME${NC}        Repository used for package existence checks"
  echo -e "   ${YELLOW}--ensure-repos${NC}          Ensure hosted/proxy/group repos exist (default)"
  echo -e "   ${YELLOW}--no-ensure-repos${NC}       Skip repository ensure step"
  echo -e "   ${YELLOW}--ensure-only${NC}          Ensure repos and exit"
  echo -e "   ${YELLOW}--nexus-user USER${NC}       Nexus username (required for Nexus access)"
  echo -e "   ${YELLOW}--nexus-pass PASS${NC}       Nexus password"
  echo -e "   ${YELLOW}-p, --project-root DIR${NC}  Project root directory"
  echo -e "   ${YELLOW}-c, --cache DIR${NC}         NuGet cache directory"
  echo -e "   ${YELLOW}--skip-restore${NC}          Skip dotnet restore step"
  echo -e "   ${YELLOW}--force${NC}                 Force upload even if package exists"
  echo -e "   ${YELLOW}-y, --yes${NC}               Non-interactive mode"
  echo -e "   ${YELLOW}-d, --dry-run${NC}           Show what would be done"
  echo -e "   ${YELLOW}-v, --verbose${NC}           Verbose output"
  echo ""
  echo -e "${BOLD}Environment Variables:${NC}"
  echo -e "   ${YELLOW}NEXUS_URL${NC}              Base Nexus URL"
  echo -e "   ${YELLOW}NEXUS_HOSTED_REPO${NC}      Hosted repo name"
  echo -e "   ${YELLOW}NEXUS_PROXY_REPO${NC}       Proxy repo name"
  echo -e "   ${YELLOW}NEXUS_GROUP_REPO${NC}       Group repo name"
  echo -e "   ${YELLOW}NEXUS_PROXY_REMOTE_URL${NC} Upstream URL for proxy"
  echo -e "   ${YELLOW}NEXUS_REPO_URL${NC}         Hosted upload URL override"
  echo -e "   ${YELLOW}NEXUS_GROUP_URL${NC}        Group URL override"
  echo -e "   ${YELLOW}NEXUS_CHECK_REPO${NC}       Repository used for checks"
  echo -e "   ${YELLOW}NEXUS_USER${NC}             Nexus username"
  echo -e "   ${YELLOW}NEXUS_PASS${NC}             Nexus password"
  echo -e "   ${YELLOW}PROJECT_ROOT${NC}           Project root directory"
  echo -e "   ${YELLOW}NUGET_CACHE${NC}            NuGet cache directory"
  echo ""
  echo -e "${BOLD}Examples:${NC}"
  echo -e "   ${DIM}# Full sync with default settings${NC}"
  echo -e "   ${GREEN}./nuget-sync.sh${NC} -y"
  echo ""
  echo -e "   ${DIM}# Ensure hosted/proxy/group and stop${NC}"
  echo -e "   ${GREEN}./nuget-sync.sh${NC} --ensure-only -y"
  echo ""
  echo -e "   ${DIM}# Dry run to preview actions${NC}"
  echo -e "   ${GREEN}./nuget-sync.sh${NC} --dry-run"
  echo ""
  echo -e "   ${DIM}# Skip restore (packages already restored)${NC}"
  echo -e "   ${GREEN}./nuget-sync.sh${NC} --skip-restore -y"
  echo ""
  echo -e "   ${DIM}# Custom Nexus URL${NC}"
  echo -e "   ${GREEN}./nuget-sync.sh${NC} --nexus-url http://nexus.example.com:8081 -y"
  echo ""
  echo -e "   ${DIM}# Verbose mode${NC}"
  echo -e "   ${GREEN}./nuget-sync.sh${NC} -v -y"
  echo ""
}

log_info() {
  echo -e "${INFO} ${BLUE}$1${NC}"
}

log_success() {
  echo -e "${CHECK} ${GREEN}$1${NC}"
}

log_warning() {
  echo -e "${WARN} ${YELLOW}$1${NC}"
}

log_error() {
  echo -e "${CROSS} ${RED}$1${NC}"
}

log_step() {
  echo -e "${ARROW} ${WHITE}$1${NC}"
}

log_verbose() {
  if $VERBOSE; then
    echo -e "   ${DIM}[verbose] $1${NC}"
  fi
}

require_cmd() {
  if ! command -v "$1" &> /dev/null; then
    echo ""
    echo -e "${RED}╔══════════════════════════════════════════════════════════════════════════════╗${NC}"
    echo -e "${RED}║${NC} ${BOLD}❌ Missing required command: $1${NC}"
    echo -e "${RED}║${NC}"
    if [[ "$1" == "dotnet" ]]; then
      echo -e "${RED}║${NC} ${CYAN}Please install .NET SDK:${NC}"
      echo -e "${RED}║${NC}   🍎 macOS:   ${YELLOW}brew install dotnet${NC}"
      echo -e "${RED}║${NC}   🪟 Windows: ${YELLOW}winget install Microsoft.DotNet.SDK.8${NC}"
      echo -e "${RED}║${NC}   🐧 Linux:   ${YELLOW}sudo apt install dotnet-sdk-8.0${NC}"
    elif [[ "$1" == "curl" ]]; then
      echo -e "${RED}║${NC} ${CYAN}Please install curl:${NC}"
      echo -e "${RED}║${NC}   🍎 macOS:   ${YELLOW}brew install curl${NC}"
      echo -e "${RED}║${NC}   🪟 Windows: ${YELLOW}winget install curl${NC}"
      echo -e "${RED}║${NC}   🐧 Linux:   ${YELLOW}sudo apt install curl${NC}"
    fi
    echo -e "${RED}╚══════════════════════════════════════════════════════════════════════════════╝${NC}"
    echo ""
    exit 1
  fi
}

ask_yes_no() {
  local prompt="$1"
  local default="${2:-n}"
  
  if $ASSUME_YES; then
    return 0
  fi
  
  local choice
  if [[ "$default" == "y" ]]; then
    read -p "$(echo -e "${WARN} ${prompt} [Y/n]: ")" choice
    choice="${choice:-y}"
  else
    read -p "$(echo -e "${WARN} ${prompt} [y/N]: ")" choice
    choice="${choice:-n}"
  fi
  
  case "$choice" in
    y|Y|yes|YES|Yes) return 0 ;;
    *) return 1 ;;
  esac
}

format_duration() {
  local seconds=$1
  if [[ $seconds -ge 3600 ]]; then
    local hours=$((seconds / 3600))
    local minutes=$(((seconds % 3600) / 60))
    local secs=$((seconds % 60))
    echo "${hours}h ${minutes}m ${secs}s"
  elif [[ $seconds -ge 60 ]]; then
    local minutes=$((seconds / 60))
    local remaining=$((seconds % 60))
    echo "${minutes}m ${remaining}s"
  else
    echo "${seconds}s"
  fi
}

format_size() {
  local bytes=$1
  if [[ $bytes -ge 1073741824 ]]; then
    printf "%.1fGB" "$(echo "$bytes / 1073741824" | bc -l)"
  elif [[ $bytes -ge 1048576 ]]; then
    printf "%.1fMB" "$(echo "$bytes / 1048576" | bc -l)"
  elif [[ $bytes -ge 1024 ]]; then
    printf "%.1fKB" "$(echo "$bytes / 1024" | bc -l)"
  else
    echo "${bytes}B"
  fi
}

show_spinner() {
  local pid=$1
  local message="$2"
  local spin_idx=0
  local start_time=$(date +%s)
  
  while kill -0 $pid 2>/dev/null; do
    local spin_char="${SPINNER_CHARS:$spin_idx:1}"
    spin_idx=$(( (spin_idx + 1) % ${#SPINNER_CHARS} ))
    
    local now=$(date +%s)
    local elapsed=$((now - start_time))
    local elapsed_str=$(format_duration $elapsed)
    
    printf "\r   ${CYAN}%s${NC} ${WHITE}%-50s${NC} ${DIM}[%s]${NC}" "$spin_char" "${message:0:50}" "$elapsed_str"
    sleep 0.1
  done
  printf "\r%-80s\r" " "
}

draw_progress_bar() {
  local current=$1
  local total=$2
  local width=30
  local percentage=$((current * 100 / total))
  local filled=$((current * width / total))
  local empty=$((width - filled))
  
  printf "["
  printf "%${filled}s" | tr ' ' '█'
  printf "%${empty}s" | tr ' ' '░'
  printf "] %3d%%" "$percentage"
}

urlencode() {
  jq -nr --arg value "$1" '$value|@uri'
}

rebuild_nexus_urls() {
  local base="${NEXUS_URL%/}"
  NEXUS_API_URL="${base}/service/rest/v1"

  if [[ -z "$NEXUS_REPO_URL" ]]; then
    NEXUS_REPO_URL="${base}/repository/${NEXUS_HOSTED_REPO}/"
  fi
  if [[ -z "$NEXUS_GROUP_URL" ]]; then
    NEXUS_GROUP_URL="${base}/repository/${NEXUS_GROUP_REPO}/"
  fi
  if [[ -z "$NEXUS_CHECK_REPO" ]]; then
    NEXUS_CHECK_REPO="$NEXUS_GROUP_REPO"
  fi

  if [[ "${NEXUS_REPO_URL}" != */ ]]; then
    NEXUS_REPO_URL="${NEXUS_REPO_URL}/"
  fi
  if [[ "${NEXUS_GROUP_URL}" != */ ]]; then
    NEXUS_GROUP_URL="${NEXUS_GROUP_URL}/"
  fi
}

require_nexus_credentials() {
  if [[ -z "$NEXUS_USER" || -z "$NEXUS_PASS" ]]; then
    log_error "NEXUS_USER and NEXUS_PASS are required; credentials must be supplied at runtime"
    exit 1
  fi
}

nexus_repo_endpoint() {
  local repo_type="$1"
  local repo_name="$2"
  echo "${NEXUS_API_URL}/repositories/nuget/${repo_type}/${repo_name}"
}

repo_exists() {
  local repo_type="$1"
  local repo_name="$2"
  local endpoint
  endpoint="$(nexus_repo_endpoint "$repo_type" "$repo_name")"

  local http_code
  http_code=$(curl -s -o /dev/null -w "%{http_code}" \
    -u "${NEXUS_USER}:${NEXUS_PASS}" \
    "$endpoint" 2>/dev/null || echo "000")

  [[ "$http_code" == "200" ]]
}

nexus_create_repo() {
  local repo_type="$1"
  local payload="$2"

  if $DRY_RUN; then
    log_verbose "[dry-run] Would create ${repo_type} repository"
    return 0
  fi

  local http_code
  http_code=$(curl -s -o /dev/null -w "%{http_code}" \
    -u "${NEXUS_USER}:${NEXUS_PASS}" \
    -H "Content-Type: application/json" \
    -X POST \
    -d "$payload" \
    "${NEXUS_API_URL}/repositories/nuget/${repo_type}" 2>/dev/null || echo "000")

  [[ "$http_code" == "200" || "$http_code" == "201" || "$http_code" == "204" ]]
}

nexus_update_repo() {
  local repo_type="$1"
  local repo_name="$2"
  local payload="$3"

  if $DRY_RUN; then
    log_verbose "[dry-run] Would update ${repo_type}/${repo_name}"
    return 0
  fi

  local endpoint
  endpoint="$(nexus_repo_endpoint "$repo_type" "$repo_name")"

  local http_code
  http_code=$(curl -s -o /dev/null -w "%{http_code}" \
    -u "${NEXUS_USER}:${NEXUS_PASS}" \
    -H "Content-Type: application/json" \
    -X PUT \
    -d "$payload" \
    "$endpoint" 2>/dev/null || echo "000")

  [[ "$http_code" == "200" || "$http_code" == "201" || "$http_code" == "204" ]]
}

ensure_nuget_repositories() {
  echo ""
  echo -e "${NEXUS} ${BOLD}Repository Ensure: hosted + proxy + group${NC}"
  echo -e "   ${GRAY}────────────────────────────────────────────────────────${NC}"

  local hosted_payload
  hosted_payload=$(jq -cn \
    --arg name "$NEXUS_HOSTED_REPO" \
    '{name:$name,online:true,storage:{blobStoreName:"default",strictContentTypeValidation:true,writePolicy:"ALLOW"},cleanup:null,component:{proprietaryComponents:false},nugetVersion:"V3"}')

  local proxy_payload
  proxy_payload=$(jq -cn \
    --arg name "$NEXUS_PROXY_REPO" \
    --arg remote "$NEXUS_PROXY_REMOTE_URL" \
    '{name:$name,online:true,storage:{blobStoreName:"default",strictContentTypeValidation:true},cleanup:null,proxy:{remoteUrl:$remote,contentMaxAge:1440,metadataMaxAge:1440},negativeCache:{enabled:true,timeToLive:1440},httpClient:{blocked:false,autoBlock:true},routingRule:null,nugetVersion:"V3"}')

  if repo_exists "hosted" "$NEXUS_HOSTED_REPO"; then
    log_success "Hosted repository exists: ${NEXUS_HOSTED_REPO}"
  else
    log_warning "Hosted repository missing: ${NEXUS_HOSTED_REPO} (creating)"
    nexus_create_repo "hosted" "$hosted_payload" || {
      log_error "Failed to create hosted repository: ${NEXUS_HOSTED_REPO}"
      return 1
    }
    log_success "Hosted repository created: ${NEXUS_HOSTED_REPO}"
  fi

  if repo_exists "proxy" "$NEXUS_PROXY_REPO"; then
    log_success "Proxy repository exists: ${NEXUS_PROXY_REPO}"
  else
    log_warning "Proxy repository missing: ${NEXUS_PROXY_REPO} (creating)"
    nexus_create_repo "proxy" "$proxy_payload" || {
      log_error "Failed to create proxy repository: ${NEXUS_PROXY_REPO}"
      return 1
    }
    log_success "Proxy repository created: ${NEXUS_PROXY_REPO}"
  fi

  if repo_exists "group" "$NEXUS_GROUP_REPO"; then
    log_success "Group repository exists: ${NEXUS_GROUP_REPO}"
  else
    log_warning "Group repository missing: ${NEXUS_GROUP_REPO} (creating)"
    local group_create_payload
    group_create_payload=$(jq -cn \
      --arg name "$NEXUS_GROUP_REPO" \
      --arg hosted "$NEXUS_HOSTED_REPO" \
      --arg proxy "$NEXUS_PROXY_REPO" \
      '{name:$name,online:true,storage:{blobStoreName:"default",strictContentTypeValidation:true},group:{memberNames:[$hosted,$proxy]}}')
    nexus_create_repo "group" "$group_create_payload" || {
      log_error "Failed to create group repository: ${NEXUS_GROUP_REPO}"
      return 1
    }
    log_success "Group repository created: ${NEXUS_GROUP_REPO}"
  fi

  if $DRY_RUN; then
    log_info "[dry-run] Skipping live group-member verification/update call"
    return 0
  fi

  local group_json
  group_json=$(curl -sS -u "${NEXUS_USER}:${NEXUS_PASS}" \
    "$(nexus_repo_endpoint "group" "$NEXUS_GROUP_REPO")" 2>/dev/null || echo "")
  if [[ -z "$group_json" ]]; then
    log_error "Failed to read group repository settings: ${NEXUS_GROUP_REPO}"
    return 1
  fi

  local update_payload
  update_payload=$(echo "$group_json" | jq -c \
    --arg hosted "$NEXUS_HOSTED_REPO" \
    --arg proxy "$NEXUS_PROXY_REPO" \
    '{name:.name,online:(.online//true),storage:{blobStoreName:(.storage.blobStoreName//"default"),strictContentTypeValidation:(.storage.strictContentTypeValidation//true)},group:{memberNames:((.group.memberNames // []) + [$hosted,$proxy] | unique)}}')

  local existing_members
  existing_members=$(echo "$group_json" | jq -r '.group.memberNames // [] | join(",")')
  local desired_members
  desired_members=$(echo "$update_payload" | jq -r '.group.memberNames | join(",")')

  if [[ "$existing_members" != "$desired_members" ]]; then
    log_warning "Group members out of sync, updating: ${NEXUS_GROUP_REPO}"
    nexus_update_repo "group" "$NEXUS_GROUP_REPO" "$update_payload" || {
      log_error "Failed to update group members for ${NEXUS_GROUP_REPO}"
      return 1
    }
    log_success "Group members updated: ${desired_members}"
  else
    log_success "Group members already synced: ${desired_members}"
  fi

  return 0
}

# ═══════════════════════════════════════════════════════════════════════════════
# Nexus Functions
# ═══════════════════════════════════════════════════════════════════════════════

check_nexus_connectivity() {
  log_info "Verifying Nexus connectivity..."

  local api_code
  api_code=$(curl -s -o /dev/null -w "%{http_code}" \
    -u "${NEXUS_USER}:${NEXUS_PASS}" \
    "${NEXUS_API_URL}/repositories" 2>/dev/null || echo "000")

  if [[ "$api_code" != "200" ]]; then
    case "$api_code" in
      401)
        log_error "Authentication failed (HTTP 401)"
        echo -e "   ${DIM}Check NEXUS_USER and NEXUS_PASS${NC}"
        ;;
      000)
        log_error "Connection failed - Nexus API unreachable"
        echo -e "   ${DIM}URL: ${NEXUS_API_URL}${NC}"
        ;;
      *)
        log_warning "Unexpected Nexus API response (HTTP $api_code)"
        ;;
    esac
    return 1
  fi

  local hosted_code group_code
  hosted_code=$(curl -s -o /dev/null -w "%{http_code}" \
    -u "${NEXUS_USER}:${NEXUS_PASS}" \
    "${NEXUS_REPO_URL}index.json" 2>/dev/null || echo "000")
  group_code=$(curl -s -o /dev/null -w "%{http_code}" \
    -u "${NEXUS_USER}:${NEXUS_PASS}" \
    "${NEXUS_GROUP_URL}index.json" 2>/dev/null || echo "000")

  if [[ "$hosted_code" != "200" ]]; then
    log_warning "Hosted repository index is not reachable (HTTP ${hosted_code})"
    echo -e "   ${DIM}URL: ${NEXUS_REPO_URL}index.json${NC}"
    return 1
  fi

  if [[ "$group_code" != "200" ]]; then
    log_warning "Group repository index is not reachable (HTTP ${group_code})"
    echo -e "   ${DIM}URL: ${NEXUS_GROUP_URL}index.json${NC}"
    return 1
  fi

  log_success "Nexus API, hosted and group endpoints are reachable"
  return 0
}

check_package_in_nexus() {
  local package="$1"
  local version="$2"
  local package_encoded version_encoded
  package_encoded=$(urlencode "$package")
  version_encoded=$(urlencode "$version")
  local check_url="${NEXUS_API_URL}/search?repository=${NEXUS_CHECK_REPO}&name=${package_encoded}&version=${version_encoded}"

  log_verbose "Checking via search API: ${NEXUS_CHECK_REPO} :: ${package} ${version}"

  local response
  response=$(curl -sS -u "${NEXUS_USER}:${NEXUS_PASS}" "$check_url" 2>/dev/null || echo "")
  if [[ -z "$response" ]]; then
    return 1
  fi

  local count
  count=$(echo "$response" | jq -r '.items | length' 2>/dev/null || echo "0")
  [[ "$count" != "0" ]]
}

upload_package_to_nexus() {
  local nupkg_path="$1"
  local package="$2"
  local version="$3"
  
  if $DRY_RUN; then
    log_verbose "[dry-run] Would upload: $package $version"
    return 0
  fi
  
  log_verbose "Uploading: $nupkg_path"
  
  # Nexus NuGet hosted requires multipart form upload
  local http_code
  http_code=$(curl -s -o /dev/null -w "%{http_code}" \
    -u "${NEXUS_USER}:${NEXUS_PASS}" \
    -X PUT \
    -F "file=@${nupkg_path};type=application/octet-stream" \
    "${NEXUS_REPO_URL}" 2>/dev/null || echo "000")
  
  case "$http_code" in
    200|201|204)
      log_verbose "Upload successful (HTTP $http_code)"
      return 0
      ;;
    400)
      log_verbose "Bad request - package may already exist (HTTP 400)"
      return 0
      ;;
    409)
      log_verbose "Conflict - package already exists (HTTP 409)"
      return 0
      ;;
    *)
      log_verbose "Upload failed (HTTP $http_code)"
      return 1
      ;;
  esac
}

# ═══════════════════════════════════════════════════════════════════════════════
# Package Functions
# ═══════════════════════════════════════════════════════════════════════════════

find_nupkg_in_cache() {
  local package="$1"
  local version="$2"
  local package_lower
  package_lower=$(echo "$package" | tr '[:upper:]' '[:lower:]')
  
  # Common paths to check
  local paths=(
    "$NUGET_CACHE/$package_lower/$version/$package_lower.$version.nupkg"
    "$NUGET_CACHE/$package/$version/$package.$version.nupkg"
    "$NUGET_CACHE/$package_lower/$version/$package.$version.nupkg"
  )
  
  for path in "${paths[@]}"; do
    if [[ -f "$path" ]]; then
      echo "$path"
      return 0
    fi
  done
  
  # Fallback: search in cache directory
  local found
  found=$(find "$NUGET_CACHE" -iname "${package_lower}.${version}.nupkg" -type f 2>/dev/null | head -1)
  if [[ -n "$found" ]]; then
    echo "$found"
    return 0
  fi
  
  return 1
}

# ═══════════════════════════════════════════════════════════════════════════════
# Core Sync Steps
# ═══════════════════════════════════════════════════════════════════════════════

step_restore_packages() {
  echo ""
  echo -e "${DOTNET} ${BOLD}Step 1/5: Restoring NuGet Packages${NC}"
  echo -e "   ${GRAY}────────────────────────────────────────────────────────${NC}"
  
  if $SKIP_RESTORE; then
    echo -e "   ${DIM}Skipped (--skip-restore)${NC}"
    return 0
  fi
  
  if $DRY_RUN; then
    echo -e "   ${YELLOW}[dry-run]${NC} Would run: dotnet restore Corevia.sln --configfile ${PROJECT_ROOT}/NuGet.config"
    return 0
  fi
  
  local start_time=$(date +%s)
  local log_file=$(mktemp)
  
  cd "$PROJECT_ROOT"
  
  # Run restore in background
  dotnet restore Corevia.sln --configfile "${PROJECT_ROOT}/NuGet.config" > "$log_file" 2>&1 &
  local pid=$!
  
  show_spinner $pid "Restoring packages..."
  
  wait $pid
  local status=$?
  
  local end_time=$(date +%s)
  local duration=$((end_time - start_time))
  
  if [[ $status -eq 0 ]]; then
    log_success "Packages restored in $(format_duration $duration)"
  else
    log_warning "Some packages may have failed to restore"
    if $VERBOSE; then
      echo -e "   ${DIM}Last 10 lines of output:${NC}"
      tail -10 "$log_file" | sed 's/^/   /'
    fi
  fi
  
  rm -f "$log_file"
  return 0
}

step_scan_projects() {
  echo ""
  echo -e "${SCAN} ${BOLD}Step 2/5: Scanning Projects for Package References${NC}"
  echo -e "   ${GRAY}────────────────────────────────────────────────────────${NC}"
  
  cd "$PROJECT_ROOT"
  
  local temp_file=$(mktemp)
  TEMP_PACKAGES_FILE="$temp_file"
  
  # Find all csproj files
  local projects
  projects=$(find . -name "*.csproj" -not -path "*/obj/*" -not -path "*/bin/*" | sort)
  local project_count
  project_count=$(echo "$projects" | wc -l | tr -d ' ')
  
  log_info "Found $project_count projects to scan"
  echo ""
  
  local scanned=0
  local start_time=$(date +%s)
  
  while IFS= read -r proj; do
    [[ -z "$proj" ]] && continue
    scanned=$((scanned + 1))
    
    local proj_name
    proj_name=$(basename "$proj" .csproj)
    
    # Show progress
    if $SHOW_PROGRESS; then
      local progress
      progress=$(draw_progress_bar $scanned $project_count)
      printf "\r   ${SCAN} %s ${WHITE}%s${NC}     " "$progress" "${proj_name:0:20}"
    fi
    
    # Extract package references
    dotnet list "$proj" package --include-transitive 2>/dev/null | \
      grep ">" | \
      awk '{print $2 " " $NF}' >> "$temp_file" 2>/dev/null || true
      
  done <<< "$projects"
  
  printf "\r%-80s\r" " "
  
  local end_time=$(date +%s)
  local duration=$((end_time - start_time))
  
  STAT_PROJECTS_SCANNED=$scanned
  STAT_TOTAL_REFERENCES=$(wc -l < "$temp_file" | tr -d ' ')
  
  log_success "Scanned $scanned projects in $(format_duration $duration)"
  log_info "Found $STAT_TOTAL_REFERENCES package references"
}

step_deduplicate() {
  echo ""
  echo -e "${SYNC} ${BOLD}Step 3/5: Removing Duplicate Entries${NC}"
  echo -e "   ${GRAY}────────────────────────────────────────────────────────${NC}"
  
  local unique_file="${TEMP_PACKAGES_FILE}.unique"
  
  # Sort and deduplicate
  sort -u "$TEMP_PACKAGES_FILE" | grep -v "^$" > "$unique_file" 2>/dev/null || true
  
  STAT_UNIQUE_PACKAGES=$(wc -l < "$unique_file" | tr -d ' ')
  STAT_DUPLICATES_REMOVED=$((STAT_TOTAL_REFERENCES - STAT_UNIQUE_PACKAGES))
  
  TEMP_UNIQUE_FILE="$unique_file"
  
  log_success "Removed $STAT_DUPLICATES_REMOVED duplicate entries"
  log_info "Unique packages: $STAT_UNIQUE_PACKAGES"
}

step_check_nexus() {
  echo ""
  echo -e "${NEXUS} ${BOLD}Step 4/5: Checking Packages Against Nexus${NC}"
  echo -e "   ${GRAY}────────────────────────────────────────────────────────${NC}"
  
  local missing_file="${TEMP_PACKAGES_FILE}.missing"
  > "$missing_file"
  
  local checked=0
  local start_time=$(date +%s)
  
  while read -r package version; do
    [[ -z "$package" || -z "$version" ]] && continue
    checked=$((checked + 1))
    
    # Show progress
    if $SHOW_PROGRESS; then
      local progress
      progress=$(draw_progress_bar $checked $STAT_UNIQUE_PACKAGES)
      printf "\r   ${NEXUS} %s ${WHITE}%s${NC}     " "$progress" "${package:0:25}"
    fi
    
    if check_package_in_nexus "$package" "$version"; then
      STAT_ALREADY_IN_NEXUS=$((STAT_ALREADY_IN_NEXUS + 1))
      log_verbose "EXISTS: $package $version"
    else
      STAT_MISSING_FROM_NEXUS=$((STAT_MISSING_FROM_NEXUS + 1))
      echo "$package $version" >> "$missing_file"
      log_verbose "MISSING: $package $version"
    fi
    
  done < "$TEMP_UNIQUE_FILE"
  
  printf "\r%-80s\r" " "
  
  local end_time=$(date +%s)
  local duration=$((end_time - start_time))
  
  TEMP_MISSING_FILE="$missing_file"
  
  log_success "Checked $STAT_UNIQUE_PACKAGES packages in $(format_duration $duration)"
  echo ""
  echo -e "   ${GRAY}├─${NC} Already in Nexus:    ${GREEN}$STAT_ALREADY_IN_NEXUS${NC}"
  echo -e "   ${GRAY}└─${NC} Missing from Nexus:  ${YELLOW}$STAT_MISSING_FROM_NEXUS${NC}"
}

step_upload_missing() {
  echo ""
  echo -e "${UPLOAD} ${BOLD}Step 5/5: Uploading Missing Packages${NC}"
  echo -e "   ${GRAY}────────────────────────────────────────────────────────${NC}"
  
  if [[ $STAT_MISSING_FROM_NEXUS -eq 0 ]]; then
    echo ""
    log_success "All packages are already in Nexus! Nothing to upload."
    return 0
  fi
  
  echo ""
  log_info "$STAT_MISSING_FROM_NEXUS packages need to be uploaded"
  echo ""
  
  if ! $ASSUME_YES && ! $DRY_RUN; then
    if ! ask_yes_no "Upload $STAT_MISSING_FROM_NEXUS packages to Nexus?"; then
      log_warning "Upload cancelled by user"
      return 0
    fi
    echo ""
  fi
  
  local uploaded=0
  local start_time=$(date +%s)
  local total_size=0
  
  while read -r package version; do
    [[ -z "$package" || -z "$version" ]] && continue
    uploaded=$((uploaded + 1))
    
    # Show progress
    if $SHOW_PROGRESS; then
      local progress
      progress=$(draw_progress_bar $uploaded $STAT_MISSING_FROM_NEXUS)
      printf "\r   ${UPLOAD} %s ${WHITE}%s %s${NC}     " "$progress" "${package:0:20}" "$version"
    fi
    
    # Find package in cache
    local nupkg_path
    if nupkg_path=$(find_nupkg_in_cache "$package" "$version"); then
      local file_size
      file_size=$(stat -f%z "$nupkg_path" 2>/dev/null || stat --printf="%s" "$nupkg_path" 2>/dev/null || echo "0")
      total_size=$((total_size + file_size))
      
      if upload_package_to_nexus "$nupkg_path" "$package" "$version"; then
        STAT_UPLOADED_SUCCESS=$((STAT_UPLOADED_SUCCESS + 1))
        log_verbose "SUCCESS: $package $version ($(format_size $file_size))"
      else
        STAT_UPLOADED_FAILED=$((STAT_UPLOADED_FAILED + 1))
        log_verbose "FAILED: $package $version"
      fi
    else
      STAT_SKIPPED_NO_CACHE=$((STAT_SKIPPED_NO_CACHE + 1))
      log_verbose "SKIPPED (not in cache): $package $version"
    fi
    
  done < "$TEMP_MISSING_FILE"
  
  printf "\r%-80s\r" " "
  
  local end_time=$(date +%s)
  local duration=$((end_time - start_time))
  
  if $DRY_RUN; then
    log_success "[dry-run] Would upload $STAT_MISSING_FROM_NEXUS packages"
  else
    log_success "Upload completed in $(format_duration $duration)"
    if [[ $total_size -gt 0 ]]; then
      log_info "Total data transferred: $(format_size $total_size)"
    fi
  fi
}

print_summary() {
  local total_end_time=$(date +%s)
  local total_duration=$((total_end_time - TOTAL_START_TIME))
  
  echo ""
  echo -e "${CYAN}╔══════════════════════════════════════════════════════════════════════════════╗${NC}"
  echo -e "${CYAN}║${NC}${WHITE}${BOLD}                               Sync Summary                                    ${NC}${CYAN}║${NC}"
  echo -e "${CYAN}╚══════════════════════════════════════════════════════════════════════════════╝${NC}"
  echo ""
  
  echo -e "   ${SCAN} ${BOLD}Scan Results:${NC}"
  echo -e "   ${GRAY}├─${NC} Projects scanned:       ${WHITE}$STAT_PROJECTS_SCANNED${NC}"
  echo -e "   ${GRAY}├─${NC} Package references:     ${WHITE}$STAT_TOTAL_REFERENCES${NC}"
  echo -e "   ${GRAY}├─${NC} Unique packages:        ${WHITE}$STAT_UNIQUE_PACKAGES${NC}"
  echo -e "   ${GRAY}└─${NC} Duplicates removed:     ${WHITE}$STAT_DUPLICATES_REMOVED${NC}"
  echo ""
  
  echo -e "   ${NEXUS} ${BOLD}Nexus Status:${NC}"
  echo -e "   ${GRAY}├─${NC} Already in Nexus:       ${GREEN}$STAT_ALREADY_IN_NEXUS${NC}"
  echo -e "   ${GRAY}└─${NC} Missing from Nexus:     ${YELLOW}$STAT_MISSING_FROM_NEXUS${NC}"
  echo ""
  
  if [[ $STAT_MISSING_FROM_NEXUS -gt 0 ]]; then
    echo -e "   ${UPLOAD} ${BOLD}Upload Results:${NC}"
    printf "   ${GRAY}├─${NC} Successfully uploaded:  ${GREEN}%d${NC}\n" "$STAT_UPLOADED_SUCCESS"
    printf "   ${GRAY}├─${NC} Failed to upload:       ${RED}%d${NC}\n" "$STAT_UPLOADED_FAILED"
    printf "   ${GRAY}└─${NC} Skipped (not in cache): ${YELLOW}%d${NC}\n" "$STAT_SKIPPED_NO_CACHE"
    echo ""
  fi
  
  echo -e "   ${GRAY}────────────────────────────────────────────────────────${NC}"
  echo -e "   ${CLOCK} ${BOLD}Total time:${NC} $(format_duration $total_duration)"
  echo ""
  
  if $DRY_RUN; then
    echo -e "   ${WARN} ${YELLOW}Dry-run mode - no changes were made${NC}"
    echo ""
  fi
  
  # Final status
  if [[ $STAT_UPLOADED_FAILED -eq 0 ]]; then
    echo -e "   ${STAR} ${GREEN}${BOLD}Sync completed successfully!${NC}"
  else
    echo -e "   ${WARN} ${YELLOW}${BOLD}Sync completed with some failures${NC}"
  fi
  echo ""
}

cleanup() {
  rm -f "${TEMP_PACKAGES_FILE:-}" "${TEMP_UNIQUE_FILE:-}" "${TEMP_MISSING_FILE:-}" 2>/dev/null || true
}

# ═══════════════════════════════════════════════════════════════════════════════
# Main Execution
# ═══════════════════════════════════════════════════════════════════════════════

main() {
  # Parse arguments
  while [[ $# -gt 0 ]]; do
    case $1 in
      -h|--help)
        print_header
        print_usage
        exit 0
        ;;
      --nexus-url)
        NEXUS_URL="$2"
        shift 2
        ;;
      -u|--url)
        NEXUS_REPO_URL="$2"
        shift 2
        ;;
      --group-url)
        NEXUS_GROUP_URL="$2"
        shift 2
        ;;
      --hosted-repo)
        NEXUS_HOSTED_REPO="$2"
        shift 2
        ;;
      --proxy-repo)
        NEXUS_PROXY_REPO="$2"
        shift 2
        ;;
      --group-repo)
        NEXUS_GROUP_REPO="$2"
        shift 2
        ;;
      --proxy-remote-url)
        NEXUS_PROXY_REMOTE_URL="$2"
        shift 2
        ;;
      --check-repo)
        NEXUS_CHECK_REPO="$2"
        shift 2
        ;;
      --ensure-repos)
        ENSURE_REPOS=true
        shift
        ;;
      --no-ensure-repos)
        ENSURE_REPOS=false
        shift
        ;;
      --ensure-only)
        ENSURE_REPOS=true
        ENSURE_ONLY=true
        shift
        ;;
      --nexus-user)
        NEXUS_USER="$2"
        shift 2
        ;;
      --nexus-pass)
        NEXUS_PASS="$2"
        shift 2
        ;;
      -p|--project-root)
        PROJECT_ROOT="$2"
        shift 2
        ;;
      -c|--cache)
        NUGET_CACHE="$2"
        shift 2
        ;;
      --skip-restore)
        SKIP_RESTORE=true
        shift
        ;;
      --force)
        FORCE_UPLOAD=true
        shift
        ;;
      -y|--yes)
        ASSUME_YES=true
        shift
        ;;
      -d|--dry-run)
        DRY_RUN=true
        shift
        ;;
      -v|--verbose)
        VERBOSE=true
        shift
        ;;
      -*)
        log_error "Unknown option: $1"
        echo ""
        print_usage
        exit 1
        ;;
      *)
        log_error "Unknown argument: $1"
        exit 1
        ;;
    esac
  done
  
  # Setup cleanup trap
  trap cleanup EXIT

  rebuild_nexus_urls
  require_nexus_credentials
  
  print_header
  print_config
  
  # Check requirements
  require_cmd dotnet
  require_cmd curl
  require_cmd jq

  if $ENSURE_REPOS; then
    ensure_nuget_repositories || {
      log_error "Repository ensure step failed"
      exit 1
    }
  fi

  if $ENSURE_ONLY; then
    log_success "Repository ensure completed"
    exit 0
  fi
  
  # Check Nexus connectivity
  if ! check_nexus_connectivity; then
    if ! $ASSUME_YES; then
      if ! ask_yes_no "Continue anyway?"; then
        log_error "Aborted."
        exit 1
      fi
    else
      log_warning "Continuing despite connectivity issues..."
    fi
  fi
  
  if $DRY_RUN; then
    echo ""
    log_warning "Dry-run mode enabled - no actual changes will be made"
  fi
  
  TOTAL_START_TIME=$(date +%s)
  
  # Run sync steps
  step_restore_packages
  step_scan_projects
  step_deduplicate
  step_check_nexus
  step_upload_missing
  
  # Print summary
  print_summary
  
  # Exit with appropriate code
  if [[ $STAT_UPLOADED_FAILED -gt 0 ]]; then
    exit 1
  fi
  exit 0
}

# Run main function
main "$@"
