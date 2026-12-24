#!/bin/bash
# ╔══════════════════════════════════════════════════════════════════════════════╗
# ║                       OnlineShop - Docker Build Tool                         ║
# ║                                                                              ║
# ║  Build and push microservice images to private registry                     ║
# ║  Usage: ./build.sh [options] [service...]                                   ║
# ╚══════════════════════════════════════════════════════════════════════════════╝

set -e

# ═══════════════════════════════════════════════════════════════════════════════
# Configuration
# ═══════════════════════════════════════════════════════════════════════════════

REGISTRY="${REGISTRY:-nexus.example.invalid:8083}"
TAG="${TAG:-latest}"
PLATFORM="${PLATFORM:-linux/amd64}"
NUGET_SOURCE="${NUGET_SOURCE:-http://nexus.example.invalid:8081/repository/nuget-group/index.json}"
DOCKER_REGISTRY="${DOCKER_REGISTRY:-$REGISTRY}"
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_ROOT="$(dirname "$(dirname "$SCRIPT_DIR")")"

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
DOCKER="🐳"
PACKAGE="📦"
GEAR="⚙️"
ARROW="➜"
STAR="⭐"
INFO="ℹ️"
BUILD_ICON="🔨"

# Spinner characters
SPINNER_CHARS="⠋⠙⠹⠸⠼⠴⠦⠧⠇⠏"

# ═══════════════════════════════════════════════════════════════════════════════
# Service Definitions (bash 3.x compatible)
# ═══════════════════════════════════════════════════════════════════════════════

# Service list: "name:dockerfile:env_file:version_key"
SERVICES=(
  "identity-service:IdentityService/IdentityService.Api/Dockerfile:IdentityService/IdentityService.Api/.env:IDENTITY_APP_VERSION"
  "otp-service:OTPService/OTPService.Api/Dockerfile:OTPService/OTPService.Api/.env:OTP_APP_VERSION"
  "notification-service:NotificationService/NotificationService.Api/Dockerfile:NotificationService/NotificationService.Api/.env:NOTIFICATION_APP_VERSION"
  "customer-service:CustomerService/CustomerService.Api/Dockerfile:CustomerService/CustomerService.Api/.env:CUSTOMER_APP_VERSION"
  "catalog-service:CatalogService/CatalogService.Api/Dockerfile:CatalogService/CatalogService.Api/.env:CATALOG_APP_VERSION"
  "basket-service:BasketService/BasketService.Api/Dockerfile:BasketService/BasketService.Api/.env:BASKET_APP_VERSION"
  "order-service:OrderService/OrderService.Api/Dockerfile:OrderService/OrderService.Api/.env:ORDER_APP_VERSION"
  "invoice-service:InvoiceService/InvoiceService.Api/Dockerfile:InvoiceService/InvoiceService.Api/.env:INVOICE_APP_VERSION"
  "payment-service:PaymentService/PaymentService.Api/Dockerfile:PaymentService/PaymentService.Api/.env:PAYMENT_APP_VERSION"
  "gateway:Gateway/Gateway.Api/Dockerfile:Gateway/Gateway.Api/.env:GATEWAY_APP_VERSION"
  "sepidar-gateway:SepidarGateway/SepidarGateway.Api/Dockerfile:SepidarGateway/SepidarGateway.Api/.env:SEPIDAR_GATEWAY_APP_VERSION"
)

# ═══════════════════════════════════════════════════════════════════════════════
# State Variables
# ═══════════════════════════════════════════════════════════════════════════════

TOTAL_START_TIME=0
DRY_RUN=false
LIST_ONLY=false
PUSH_ONLY=false
BUILD_ONLY=false
VERBOSE=false
AUTO_VERSION=true
TAG_OVERRIDE=false
SELECTED_SERVICES=()
CLEANUP_IMAGES=false
CLEANUP_CACHE=false
INTERACTIVE=true
YES_TO_ALL=false

# Result tracking arrays
RESULT_NAMES=()
RESULT_STATUS=()
RESULT_TIMES=()

# ═══════════════════════════════════════════════════════════════════════════════
# Helper Functions
# ═══════════════════════════════════════════════════════════════════════════════

get_service_dockerfile() {
  local service_name="$1"
  for entry in "${SERVICES[@]}"; do
    IFS=':' read -r name dockerfile env_file version_key <<< "$entry"
    if [[ "$name" == "$service_name" ]]; then
      echo "$dockerfile"
      return 0
    fi
  done
  echo ""
  return 1
}

get_service_env_file() {
  local service_name="$1"
  for entry in "${SERVICES[@]}"; do
    IFS=':' read -r name dockerfile env_file version_key <<< "$entry"
    if [[ "$name" == "$service_name" ]]; then
      echo "$env_file"
      return 0
    fi
  done
  echo ""
  return 1
}

get_service_version_key() {
  local service_name="$1"
  for entry in "${SERVICES[@]}"; do
    IFS=':' read -r name dockerfile env_file version_key <<< "$entry"
    if [[ "$name" == "$service_name" ]]; then
      echo "$version_key"
      return 0
    fi
  done
  echo ""
  return 1
}

get_service_version() {
  local service_name="$1"
  local env_file
  local version_key
  env_file=$(get_service_env_file "$service_name")
  version_key=$(get_service_version_key "$service_name")
  
  local full_path="${PROJECT_ROOT}/${env_file}"
  if [[ -f "$full_path" && -n "$version_key" ]]; then
    local version
    version=$(grep "^${version_key}=" "$full_path" 2>/dev/null | cut -d'=' -f2 | tr -d ' \r\n')
    if [[ -n "$version" ]]; then
      echo "$version"
      return 0
    fi
  fi
  echo "latest"
  return 1
}

get_service_names() {
  for entry in "${SERVICES[@]}"; do
    IFS=':' read -r name dockerfile env_file version_key <<< "$entry"
    echo "$name"
  done
}

service_exists() {
  local service_name="$1"
  for entry in "${SERVICES[@]}"; do
    IFS=':' read -r name dockerfile env_file version_key <<< "$entry"
    if [[ "$name" == "$service_name" ]]; then
      return 0
    fi
  done
  return 1
}

print_header() {
  echo ""
  echo -e "${CYAN}╔══════════════════════════════════════════════════════════════════════════════╗${NC}"
  echo -e "${CYAN}║${NC}${WHITE}${BOLD}                       OnlineShop - Docker Build Tool                         ${NC}${CYAN}║${NC}"
  echo -e "${CYAN}╚══════════════════════════════════════════════════════════════════════════════╝${NC}"
  echo ""
}

print_config() {
  echo -e "${GEAR} ${BOLD}Configuration:${NC}"
  echo -e "   ${GRAY}├─${NC} Registry:    ${YELLOW}${REGISTRY}${NC}"
  if $TAG_OVERRIDE; then
    echo -e "   ${GRAY}├─${NC} Tag:         ${YELLOW}${TAG} (fixed)${NC}"
  else
    echo -e "   ${GRAY}├─${NC} Tag:         ${YELLOW}auto (from .env)${NC}"
  fi
  echo -e "   ${GRAY}├─${NC} Platform:    ${YELLOW}${PLATFORM}${NC}"
  echo -e "   ${GRAY}├─${NC} NuGet:       ${YELLOW}${NUGET_SOURCE}${NC}"
  echo -e "   ${GRAY}└─${NC} Project:     ${YELLOW}${PROJECT_ROOT}${NC}"
  echo ""
}

check_docker_daemon() {
  # Check if Docker is installed
  if ! command -v docker &> /dev/null; then
    echo ""
    echo -e "${RED}╔══════════════════════════════════════════════════════════════════════════════╗${NC}"
    echo -e "${RED}║${NC} ${BOLD}❌ Docker is not installed!${NC}"
    echo -e "${RED}║${NC}"
    echo -e "${RED}║${NC} ${BOLD}Please install Docker Desktop before running this script.${NC}"
    echo -e "${RED}║${NC}"
    echo -e "${RED}║${NC} ${CYAN}🍎 On macOS:${NC}"
    echo -e "${RED}║${NC}   1. Download from: ${YELLOW}https://www.docker.com/products/docker-desktop${NC}"
    echo -e "${RED}║${NC}   2. Run Docker.dmg installer"
    echo -e "${RED}║${NC}   3. Or use Homebrew: ${YELLOW}brew install docker docker-compose${NC}"
    echo -e "${RED}║${NC}"
    echo -e "${RED}║${NC} ${CYAN}🪟 On Windows:${NC}"
    echo -e "${RED}║${NC}   1. Download: ${YELLOW}https://www.docker.com/products/docker-desktop${NC}"
    echo -e "${RED}║${NC}   2. Run Docker Desktop installer (.exe)"
    echo -e "${RED}║${NC}   3. Enable WSL2 backend in settings"
    echo -e "${RED}║${NC}   4. Or use Chocolatey: ${YELLOW}choco install docker-desktop${NC}"
    echo -e "${RED}║${NC}"
    echo -e "${RED}║${NC} ${CYAN}🐧 On Linux:${NC}"
    echo -e "${RED}║${NC}   ${YELLOW}Ubuntu/Debian:${NC}"
    echo -e "${RED}║${NC}   $ sudo apt-get update"
    echo -e "${RED}║${NC}   $ sudo apt-get install docker.io docker-compose"
    echo -e "${RED}║${NC}   $ sudo usermod -aG docker \$USER"
    echo -e "${RED}║${NC}"
    echo -e "${RED}║${NC}   ${YELLOW}Fedora/RHEL:${NC}"
    echo -e "${RED}║${NC}   $ sudo dnf install docker docker-compose"
    echo -e "${RED}║${NC}   $ sudo usermod -aG docker \$USER"
    echo -e "${RED}║${NC}"
    echo -e "${RED}║${NC}   ${YELLOW}Arch:${NC}"
    echo -e "${RED}║${NC}   $ sudo pacman -S docker docker-compose"
    echo -e "${RED}║${NC}   $ sudo usermod -aG docker \$USER"
    echo -e "${RED}║${NC}"
    echo -e "${RED}║${NC} ${CYAN}✅ After installation, restart your system or:${NC}"
    echo -e "${RED}║${NC}   ${YELLOW}source /etc/profile${NC}"
    echo -e "${RED}║${NC}"
    echo -e "${RED}╚══════════════════════════════════════════════════════════════════════════════╝${NC}"
    echo ""
    exit 1
  fi

  # Check if Docker daemon is running
  if ! docker info > /dev/null 2>&1; then
    echo ""
    echo -e "${RED}╔══════════════════════════════════════════════════════════════════════════════╗${NC}"
    echo -e "${RED}║${NC} ${BOLD}❌ Docker Daemon is not running!${NC}"
    echo -e "${RED}║${NC}"
    echo -e "${RED}║${NC} ${BOLD}Please start Docker before running this script.${NC}"
    echo -e "${RED}║${NC}"
    echo -e "${RED}║${NC} ${CYAN}🍎 On macOS:${NC}"
    echo -e "${RED}║${NC}   • Open ${YELLOW}Docker.app${NC} from Applications"
    echo -e "${RED}║${NC}   • Or use: ${YELLOW}open /Applications/Docker.app${NC}"
    echo -e "${RED}║${NC}   • Or use Homebrew: ${YELLOW}brew services start docker${NC}"
    echo -e "${RED}║${NC}"
    echo -e "${RED}║${NC} ${CYAN}🪟 On Windows (PowerShell as Admin):${NC}"
    echo -e "${RED}║${NC}   • Click ${YELLOW}Docker Desktop${NC} icon in Start Menu"
    echo -e "${RED}║${NC}   • Or PowerShell: ${YELLOW}Start-Process 'C:\\Program Files\\Docker\\Docker\\Docker.exe'${NC}"
    echo -e "${RED}║${NC}   • Or WSL2: ${YELLOW}wsl --list --verbose${NC} (check STATE = Running)"
    echo -e "${RED}║${NC}"
    echo -e "${RED}║${NC} ${CYAN}🐧 On Linux:${NC}"
    echo -e "${RED}║${NC}   • Run: ${YELLOW}sudo systemctl start docker${NC}"
    echo -e "${RED}║${NC}   • Or: ${YELLOW}sudo service docker start${NC}"
    echo -e "${RED}║${NC}   • Or: ${YELLOW}sudo dockerd${NC} (if running standalone)"
    echo -e "${RED}║${NC}"
    echo -e "${RED}║${NC} ${CYAN}✅ Verify Docker is running:${NC}"
    echo -e "${RED}║${NC}   ${YELLOW}docker ps${NC}"
    echo -e "${RED}║${NC}"
    echo -e "${RED}╚══════════════════════════════════════════════════════════════════════════════╝${NC}"
    echo ""
    exit 1
  fi
}

prepare_nuget_secret() {
  # A push-only or dry-run invocation does not restore packages. Real builds
  # must receive credentials through the ephemeral BuildKit secret path.
  if $DRY_RUN || $PUSH_ONLY; then
    return 0
  fi

  if [[ -z "${NEXUS_USER:-}" || -z "${NEXUS_PASSWORD:-}" ]]; then
    log_error "NEXUS_USER and NEXUS_PASSWORD are required for private NuGet restore"
    return 1
  fi

  export NUGET_CONFIG
  NUGET_CONFIG="$(sh "${PROJECT_ROOT}/.ci/create-nuget-config.sh")"
}

print_usage() {
  echo -e "${INFO} ${BOLD}Usage:${NC}"
  echo -e "   ${GREEN}./build.sh${NC} [options] [service...]"
  echo ""
  echo -e "${BOLD}Options:${NC}"
  echo -e "   ${YELLOW}-h, --help${NC}           Show this help message"
  echo -e "   ${YELLOW}-l, --list${NC}           List available services"
  echo -e "   ${YELLOW}-d, --dry-run${NC}        Show what would be done without executing"
  echo -e "   ${YELLOW}-b, --build-only${NC}     Build images without pushing"
  echo -e "   ${YELLOW}-p, --push-only${NC}      Push existing images without building"
  echo -e "   ${YELLOW}-v, --verbose${NC}        Show detailed output"
  echo -e "   ${YELLOW}-t, --tag TAG${NC}        Set fixed tag for all services (overrides .env version)"
  echo -e "   ${YELLOW}-r, --registry R${NC}     Set registry address"
  echo -e "   ${YELLOW}--platform PLAT${NC}      Set target platform (default: linux/amd64)"
  echo -e "                       Examples: linux/amd64, linux/arm64, linux/arm/v7"
  echo -e "   ${YELLOW}-c, --cleanup${NC}        Cleanup images and containers before build"
  echo -e "   ${YELLOW}--cleanup-cache${NC}      Clear Docker build cache"
  echo -e "   ${YELLOW}-y, --yes${NC}            Answer yes to all prompts (non-interactive)"
  echo ""
  echo -e "${BOLD}Environment Variables:${NC}"
  echo -e "   ${YELLOW}REGISTRY${NC}          Override default registry (nexus.example.invalid:8083)"
  echo -e "   ${YELLOW}TAG${NC}               Override default tag (latest)"
  echo -e "   ${YELLOW}PLATFORM${NC}          Override default platform (linux/amd64)"
  echo -e "   ${YELLOW}NUGET_SOURCE${NC}      Override NuGet source URL"
  echo -e "   ${YELLOW}NEXUS_USER${NC}        Nexus username for private restore"
  echo -e "   ${YELLOW}NEXUS_PASSWORD${NC}    Nexus password for private restore"
  echo ""
  echo -e "${BOLD}Examples:${NC}"
  echo -e "   ${DIM}# Build and push all services (version from .env)${NC}"
  echo -e "   ${GREEN}./build.sh${NC}"
  echo ""
  echo -e "   ${DIM}# Build specific service${NC}"
  echo -e "   ${GREEN}./build.sh${NC} identity-service"
  echo ""
  echo -e "   ${DIM}# Dry run${NC}"
  echo -e "   ${GREEN}./build.sh${NC} --dry-run"
  echo ""
  echo -e "   ${DIM}# Build only (no push)${NC}"
  echo -e "   ${GREEN}./build.sh${NC} --build-only"
  echo ""
  echo -e "   ${DIM}# Override version with fixed tag${NC}"
  echo -e "   ${GREEN}./build.sh${NC} --tag v1.0.0"
  echo ""
  echo -e "   ${DIM}# Build for ARM64 architecture${NC}"
  echo -e "   ${GREEN}./build.sh${NC} --platform linux/arm64"
  echo ""
  echo -e "   ${DIM}# Cleanup before build (remove old images/containers)${NC}"
  echo -e "   ${GREEN}./build.sh${NC} --cleanup"
  echo ""
  echo -e "   ${DIM}# Full cleanup including cache (non-interactive)${NC}"
  echo -e "   ${GREEN}./build.sh${NC} --cleanup --cleanup-cache -y"
  echo ""
  echo -e "   ${DIM}# Use custom registry${NC}"
  echo -e "   ${GREEN}REGISTRY=myregistry.io ./build.sh${NC}"
  echo ""
}

print_services() {
  echo -e "${PACKAGE} ${BOLD}Available Services:${NC}"
  echo ""
  printf "   ${GRAY}%-20s %-12s %-40s${NC}\n" "SERVICE" "VERSION" "DOCKERFILE"
  echo -e "   ${GRAY}────────────────────────────────────────────────────────────────────────────${NC}"
  for entry in "${SERVICES[@]}"; do
    IFS=':' read -r name dockerfile env_file version_key <<< "$entry"
    local version
    version=$(get_service_version "$name")
    if [[ -f "${PROJECT_ROOT}/${dockerfile}" ]]; then
      printf "   ${GREEN}%-20s${NC} ${CYAN}%-12s${NC} ${WHITE}%-40s${NC}\n" "$name" "$version" "$dockerfile"
    else
      printf "   ${RED}%-20s${NC} ${DIM}%-12s${NC} ${DIM}%-40s (missing)${NC}\n" "$name" "$version" "$dockerfile"
    fi
  done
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

ask_yes_no() {
  local prompt="$1"
  local default="${2:-n}"
  
  if $YES_TO_ALL; then
    return 0
  fi
  
  if ! $INTERACTIVE; then
    [[ "$default" == "y" ]] && return 0 || return 1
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
  if [[ $seconds -ge 60 ]]; then
    local minutes=$((seconds / 60))
    local remaining=$((seconds % 60))
    echo "${minutes}m ${remaining}s"
  else
    echo "${seconds}s"
  fi
}

# ═══════════════════════════════════════════════════════════════════════════════
# Cleanup Functions
# ═══════════════════════════════════════════════════════════════════════════════

cleanup_service_image() {
  local service="$1"
  local tag="$2"
  local image_name="${REGISTRY}/${service}:${tag}"
  
  # Check if image exists
  if docker image inspect "$image_name" &>/dev/null; then
    log_info "Found existing image: ${image_name}"
    
    # Find and stop containers using this image
    local containers
    containers=$(docker ps -a --filter "ancestor=${image_name}" --format "{{.ID}}" 2>/dev/null)
    
    if [[ -n "$containers" ]]; then
      log_warning "Found containers using this image"
      for container_id in $containers; do
        local container_name
        container_name=$(docker inspect --format '{{.Name}}' "$container_id" 2>/dev/null | sed 's/^\///')
        local container_status
        container_status=$(docker inspect --format '{{.State.Status}}' "$container_id" 2>/dev/null)
        
        echo -e "   ${GRAY}├─${NC} Container: ${CYAN}${container_name}${NC} (${container_status})"
        
        if [[ "$container_status" == "running" ]]; then
          if $DRY_RUN; then
            echo -e "   ${DIM}Would stop: docker stop ${container_id}${NC}"
          else
            docker stop "$container_id" &>/dev/null
            log_success "Stopped container: ${container_name}"
          fi
        fi
        
        if $DRY_RUN; then
          echo -e "   ${DIM}Would remove: docker rm ${container_id}${NC}"
        else
          docker rm "$container_id" &>/dev/null
          log_success "Removed container: ${container_name}"
        fi
      done
    fi
    
    # Remove the image
    if $DRY_RUN; then
      echo -e "   ${DIM}Would remove: docker rmi ${image_name}${NC}"
    else
      docker rmi "$image_name" &>/dev/null
      log_success "Removed image: ${image_name}"
    fi
    return 0
  else
    echo -e "   ${DIM}No existing image found: ${image_name}${NC}"
    return 1
  fi
}

cleanup_build_cache() {
  log_info "Cleaning Docker build cache..."
  
  if $DRY_RUN; then
    echo -e "   ${DIM}Would run: docker builder prune -f${NC}"
    return 0
  fi
  
  local cache_size
  cache_size=$(docker system df --format '{{.BuildCache}}' 2>/dev/null | head -1)
  
  echo -e "   ${GRAY}Current build cache usage: ${YELLOW}${cache_size}${NC}"
  
  docker builder prune -f &>/dev/null
  log_success "Build cache cleared"
  return 0
}

prompt_cleanup() {
  local services_to_check=("$@")
  local images_found=()
  
  echo ""
  echo -e "${GEAR} ${BOLD}Pre-build Cleanup Check${NC}"
  echo -e "   ${GRAY}────────────────────────────────────────${NC}"
  
  # Check each service for existing images
  for service in "${services_to_check[@]}"; do
    local current_tag="$TAG"
    if $AUTO_VERSION; then
      current_tag=$(get_service_version "$service")
    fi
    local image_name="${REGISTRY}/${service}:${current_tag}"
    
    if docker image inspect "$image_name" &>/dev/null; then
      images_found+=("$service:$current_tag")
      local image_size
      image_size=$(docker image inspect "$image_name" --format '{{.Size}}' 2>/dev/null | awk '{printf "%.1fMB", $1/1024/1024}')
      echo -e "   ${PACKAGE} ${CYAN}${service}:${current_tag}${NC} (${image_size})"
      
      # Check for running containers
      local containers
      containers=$(docker ps --filter "ancestor=${image_name}" --format "{{.Names}}" 2>/dev/null)
      if [[ -n "$containers" ]]; then
        for c in $containers; do
          echo -e "      ${GRAY}└─${NC} ${YELLOW}Running:${NC} ${c}"
        done
      fi
    fi
  done
  
  if [[ ${#images_found[@]} -eq 0 ]]; then
    echo -e "   ${DIM}No existing images found for selected services${NC}"
    echo ""
    return
  fi
  
  echo ""
  
  # Ask about image cleanup
  if ! $CLEANUP_IMAGES; then
    if ask_yes_no "Remove existing images and containers before build?"; then
      CLEANUP_IMAGES=true
    fi
  fi
  
  # Ask about cache cleanup
  if ! $CLEANUP_CACHE; then
    if ask_yes_no "Clear Docker build cache for fresh build?"; then
      CLEANUP_CACHE=true
    fi
  fi
  
  echo ""
  
  # Perform cleanup if requested
  if $CLEANUP_IMAGES; then
    echo -e "${GEAR} ${BOLD}Cleaning up images and containers...${NC}"
    for item in "${images_found[@]}"; do
      local service="${item%:*}"
      local tag="${item#*:}"
      cleanup_service_image "$service" "$tag"
    done
    echo ""
  fi
  
  if $CLEANUP_CACHE; then
    cleanup_build_cache
    echo ""
  fi
}

# ═══════════════════════════════════════════════════════════════════════════════
# Core Functions
# ═══════════════════════════════════════════════════════════════════════════════

build_service() {
  local service=$1
  local dockerfile
  dockerfile=$(get_service_dockerfile "$service")
  
  # Determine tag: use auto-version if enabled, otherwise use global TAG
  local current_tag="$TAG"
  if $AUTO_VERSION; then
    current_tag=$(get_service_version "$service")
  fi
  
  local image_name="${REGISTRY}/${service}:${current_tag}"
  local start_time=$(date +%s)

  if [[ ! -f "${PROJECT_ROOT}/${dockerfile}" ]]; then
    log_error "Dockerfile not found: ${dockerfile}"
    RESULT_NAMES+=("$service")
    RESULT_STATUS+=("missing")
    RESULT_TIMES+=(0)
    return 1
  fi

  if $DRY_RUN; then
    echo -e "   ${DIM}Would run: docker build --platform ${PLATFORM} --secret id=nuget_config,env=NUGET_CONFIG --build-arg DOCKER_REGISTRY=${DOCKER_REGISTRY} -t ${image_name} -f ${dockerfile} .${NC}"
    RESULT_NAMES+=("$service")
    RESULT_STATUS+=("dry-run")
    RESULT_TIMES+=(0)
    return 0
  fi

  echo -e "   ${BUILD_ICON} Building ${CYAN}${service}:${current_tag}${NC} [${YELLOW}${PLATFORM}${NC}]"

  local log_file=$(mktemp)
  local build_status=0
  
  if $VERBOSE; then
    docker buildx build \
      --platform "${PLATFORM}" \
      --secret id=nuget_config,env=NUGET_CONFIG \
      --build-arg DOCKER_REGISTRY="${DOCKER_REGISTRY}" \
      --progress=plain \
      --load \
      -t "${image_name}" \
      -f "${PROJECT_ROOT}/${dockerfile}" \
      "${PROJECT_ROOT}" 2>&1 | tee "$log_file"
    build_status=${PIPESTATUS[0]}
  else
    # Start build in background using buildx for cross-platform support
    docker buildx build \
      --platform "${PLATFORM}" \
      --secret id=nuget_config,env=NUGET_CONFIG \
      --build-arg DOCKER_REGISTRY="${DOCKER_REGISTRY}" \
      --progress=plain \
      --load \
      -t "${image_name}" \
      -f "${PROJECT_ROOT}/${dockerfile}" \
      "${PROJECT_ROOT}" > "$log_file" 2>&1 &
    local build_pid=$!
    
    # Show progress with spinner
    local spin_idx=0
    local last_step=""
    local elapsed=0
    
    while kill -0 $build_pid 2>/dev/null; do
      # Get current step from log
      local current_step=$(grep -o '\[.*\]' "$log_file" 2>/dev/null | tail -1 | head -c 40)
      if [[ -n "$current_step" ]]; then
        last_step="$current_step"
      fi
      
      # Get spinner character
      local spin_char="${SPINNER_CHARS:$spin_idx:1}"
      spin_idx=$(( (spin_idx + 1) % ${#SPINNER_CHARS} ))
      
      # Calculate elapsed time
      local now=$(date +%s)
      elapsed=$((now - start_time))
      local elapsed_str=$(format_duration $elapsed)
      
      # Print progress
      printf "\r   ${CYAN}%s${NC} ${GRAY}%-35s${NC} ${DIM}[%s]${NC}" "$spin_char" "${last_step:0:35}" "$elapsed_str"
      
      sleep 0.1
    done
    
    # Get exit status
    wait $build_pid
    build_status=$?
    
    # Clear progress line
    printf "\r%-80s\r" " "
  fi

  local end_time=$(date +%s)
  local duration=$((end_time - start_time))

  if [[ $build_status -eq 0 ]]; then
    log_success "Built ${service}:${current_tag} in $(format_duration $duration)"
    RESULT_NAMES+=("$service")
    RESULT_STATUS+=("success")
    RESULT_TIMES+=($duration)
    rm -f "$log_file"
    return 0
  else
    log_error "Failed to build ${service}"
    echo -e "   ${DIM}Last 20 lines of build log:${NC}"
    tail -20 "$log_file" | sed 's/^/   /'
    RESULT_NAMES+=("$service")
    RESULT_STATUS+=("failed")
    RESULT_TIMES+=($duration)
    rm -f "$log_file"
    return 1
  fi
}

push_service() {
  local service=$1
  
  # Determine tag: use auto-version if enabled, otherwise use global TAG
  local current_tag="$TAG"
  if $AUTO_VERSION; then
    current_tag=$(get_service_version "$service")
  fi
  
  local image_name="${REGISTRY}/${service}:${current_tag}"
  local start_time=$(date +%s)

  if $DRY_RUN; then
    echo -e "   ${DIM}Would run: docker push ${image_name}${NC}"
    return 0
  fi

  echo -e "   ${ROCKET} Pushing ${CYAN}${service}:${current_tag}${NC}..."

  local log_file=$(mktemp)
  local push_status=0

  if $VERBOSE; then
    docker push "${image_name}" 2>&1 | tee "$log_file"
    push_status=${PIPESTATUS[0]}
  else
    # Start push in background
    docker push "${image_name}" > "$log_file" 2>&1 &
    local push_pid=$!
    
    # Show progress with spinner
    local spin_idx=0
    local last_layer=""
    
    while kill -0 $push_pid 2>/dev/null; do
      # Get current layer from log
      local current_layer=$(grep -E "^[a-f0-9]+:" "$log_file" 2>/dev/null | tail -1 | cut -d: -f1 | head -c 12)
      local current_status=$(grep -E "^[a-f0-9]+:" "$log_file" 2>/dev/null | tail -1 | cut -d: -f2- | head -c 30)
      
      if [[ -n "$current_layer" ]]; then
        last_layer="$current_layer"
      fi
      
      # Get spinner character
      local spin_char="${SPINNER_CHARS:$spin_idx:1}"
      spin_idx=$(( (spin_idx + 1) % ${#SPINNER_CHARS} ))
      
      # Calculate elapsed time
      local now=$(date +%s)
      local elapsed=$((now - start_time))
      local elapsed_str=$(format_duration $elapsed)
      
      # Print progress
      if [[ -n "$last_layer" ]]; then
        printf "\r   ${CYAN}%s${NC} ${GRAY}[%s] %-25s${NC} ${DIM}[%s]${NC}" "$spin_char" "$last_layer" "${current_status:0:25}" "$elapsed_str"
      else
        printf "\r   ${CYAN}%s${NC} ${GRAY}Preparing...${NC} ${DIM}[%s]${NC}" "$spin_char" "$elapsed_str"
      fi
      
      sleep 0.1
    done
    
    # Get exit status
    wait $push_pid
    push_status=$?
    
    # Clear progress line
    printf "\r%-80s\r" " "
  fi

  local end_time=$(date +%s)
  local duration=$((end_time - start_time))

  if [[ $push_status -eq 0 ]]; then
    log_success "Pushed ${service}:${current_tag} in $(format_duration $duration)"
    rm -f "$log_file"
    return 0
  else
    log_error "Failed to push ${service}"
    echo -e "   ${DIM}Last 10 lines of push log:${NC}"
    tail -10 "$log_file" | sed 's/^/   /'
    rm -f "$log_file"
    return 1
  fi
}

process_service() {
  local service=$1
  
  echo ""
  echo -e "${DOCKER} ${BOLD}Processing: ${MAGENTA}${service}${NC}"
  echo -e "   ${GRAY}────────────────────────────────────────${NC}"

  local build_success=true

  if ! $PUSH_ONLY; then
    if ! build_service "$service"; then
      build_success=false
    fi
  fi

  if ! $BUILD_ONLY; then
    if $PUSH_ONLY || $build_success; then
      # For push-only mode or after successful build
      local last_idx=$((${#RESULT_STATUS[@]} - 1))
      if $PUSH_ONLY || [[ $last_idx -lt 0 ]] || [[ "${RESULT_STATUS[$last_idx]}" != "failed" ]]; then
        if ! push_service "$service"; then
          return 1
        fi
      fi
    fi
  fi

  return 0
}

print_summary() {
  local total_end_time=$(date +%s)
  local total_duration=$((total_end_time - TOTAL_START_TIME))
  
  echo ""
  echo -e "${CYAN}╔══════════════════════════════════════════════════════════════════════════════╗${NC}"
  echo -e "${CYAN}║${NC}${WHITE}${BOLD}                              Build Summary                                   ${NC}${CYAN}║${NC}"
  echo -e "${CYAN}╚══════════════════════════════════════════════════════════════════════════════╝${NC}"
  echo ""
  
  local success_count=0
  local failed_count=0
  local skipped_count=0

  printf "   ${GRAY}%-20s %-12s %-15s${NC}\n" "SERVICE" "STATUS" "DURATION"
  echo -e "   ${GRAY}────────────────────────────────────────────────────${NC}"
  
  for i in "${!RESULT_NAMES[@]}"; do
    local service="${RESULT_NAMES[$i]}"
    local status="${RESULT_STATUS[$i]}"
    local duration="${RESULT_TIMES[$i]}"
    local duration_str=$(format_duration "$duration")
    
    case $status in
      "success")
        printf "   ${GREEN}%-20s${NC} ${GREEN}%-12s${NC} ${WHITE}%-15s${NC}\n" "$service" "✓ Success" "$duration_str"
        ((success_count+=1))
        ;;
      "failed")
        printf "   ${RED}%-20s${NC} ${RED}%-12s${NC} ${WHITE}%-15s${NC}\n" "$service" "✗ Failed" "$duration_str"
        ((failed_count+=1))
        ;;
      "dry-run")
        printf "   ${YELLOW}%-20s${NC} ${YELLOW}%-12s${NC} ${DIM}%-15s${NC}\n" "$service" "○ Dry-run" "-"
        ;;
      "missing")
        printf "   ${RED}%-20s${NC} ${RED}%-12s${NC} ${DIM}%-15s${NC}\n" "$service" "! Missing" "-"
        ((failed_count+=1))
        ;;
      *)
        printf "   ${GRAY}%-20s${NC} ${GRAY}%-12s${NC} ${DIM}%-15s${NC}\n" "$service" "- Skipped" "-"
        ((skipped_count+=1))
        ;;
    esac
  done

  echo ""
  echo -e "   ${GRAY}────────────────────────────────────────────────────${NC}"
  echo -e "   ${CLOCK} ${BOLD}Total time:${NC} $(format_duration $total_duration)"
  echo ""
  
  if $DRY_RUN; then
    echo -e "   ${WARN} ${YELLOW}Dry-run mode - no changes were made${NC}"
  else
    echo -e "   ${STAR} ${GREEN}Success: ${success_count}${NC}  ${CROSS} ${RED}Failed: ${failed_count}${NC}  ${GRAY}Skipped: ${skipped_count}${NC}"
  fi
  echo ""

  if [[ $failed_count -gt 0 ]]; then
    return 1
  fi
  return 0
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
      -l|--list)
        print_header
        print_services
        exit 0
        ;;
      -d|--dry-run)
        DRY_RUN=true
        shift
        ;;
      -b|--build-only)
        BUILD_ONLY=true
        shift
        ;;
      -p|--push-only)
        PUSH_ONLY=true
        shift
        ;;
      -v|--verbose)
        VERBOSE=true
        shift
        ;;
      -t|--tag)
        TAG="$2"
        TAG_OVERRIDE=true
        AUTO_VERSION=false
        shift 2
        ;;
      --platform)
        PLATFORM="$2"
        shift 2
        ;;
      -r|--registry)
        REGISTRY="$2"
        shift 2
        ;;
      -c|--cleanup)
        CLEANUP_IMAGES=true
        shift
        ;;
      --cleanup-cache)
        CLEANUP_CACHE=true
        shift
        ;;
      -y|--yes)
        YES_TO_ALL=true
        shift
        ;;
      -*)
        log_error "Unknown option: $1"
        print_usage
        exit 1
        ;;
      *)
        if service_exists "$1"; then
          SELECTED_SERVICES+=("$1")
        else
          log_error "Unknown service: $1"
          print_services
          exit 1
        fi
        shift
        ;;
    esac
  done

  # If no services selected, use all
  if [[ ${#SELECTED_SERVICES[@]} -eq 0 ]]; then
    while IFS= read -r name; do
      SELECTED_SERVICES+=("$name")
    done < <(get_service_names)
  fi

  print_header
  print_config

  # Check if Docker daemon is running
  check_docker_daemon

  if $DRY_RUN; then
    log_warning "Dry-run mode enabled - no actual builds or pushes will occur"
    echo ""
  fi

  prepare_nuget_secret

  # Prompt for cleanup if not in push-only mode
  if ! $PUSH_ONLY; then
    prompt_cleanup "${SELECTED_SERVICES[@]}"
  fi

  TOTAL_START_TIME=$(date +%s)

  log_info "Processing ${#SELECTED_SERVICES[@]} service(s)..."

  local exit_code=0
  for service in "${SELECTED_SERVICES[@]}"; do
    if ! process_service "$service"; then
      exit_code=1
    fi
  done

  print_summary
  exit $exit_code
}

# Run main function
main "$@"
