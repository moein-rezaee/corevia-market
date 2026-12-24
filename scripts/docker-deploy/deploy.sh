#!/bin/bash
# ╔══════════════════════════════════════════════════════════════════════════════╗
# ║                    OnlineShop - Docker Deploy Tool                           ║
# ║                                                                              ║
# ║  Deploy microservices to a remote Docker Compose environment                ║
# ║  Usage: ./deploy.sh [options] [service...]                                  ║
# ╚══════════════════════════════════════════════════════════════════════════════╝

set -e
set -o pipefail

# ═══════════════════════════════════════════════════════════════════════════════
# Configuration
# ═══════════════════════════════════════════════════════════════════════════════

DEPLOY_SERVER="${DEPLOY_SERVER:-198.51.100.155}"
DEPLOY_USER="${DEPLOY_USER:-ubuntu}"
DEPLOY_SSH_KEY="${DEPLOY_SSH_KEY:-~/.ssh/ar-online-shop-privatekey.pem}"
DEPLOY_SSH_KEY="${DEPLOY_SSH_KEY/#\~/$HOME}"
DEPLOY_REGISTRY="${DEPLOY_REGISTRY:-nexus.example.invalid:8083}"
DEPLOY_MODE="${DEPLOY_MODE:-}"  # Source: 'local' or 'remote'
DEPLOY_TARGET="${DEPLOY_TARGET:-remote}"  # Target: 'remote' or 'local'
DEPLOY_COMPOSE_DIR_DEFAULT="/opt/onlineshop"
DEPLOY_COMPOSE_DIR_IS_SET=false
if [[ -n "${DEPLOY_COMPOSE_DIR+x}" ]]; then
    DEPLOY_COMPOSE_DIR_IS_SET=true
fi
DEPLOY_COMPOSE_DIR="${DEPLOY_COMPOSE_DIR:-$DEPLOY_COMPOSE_DIR_DEFAULT}"
STUB_COMPOSE_FILE=".deploy-deps.yml"
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PROJECT_ROOT="$(dirname "$(dirname "$SCRIPT_DIR")")"
HOST_ARCH="$(uname -m)"
LOCAL_PULL_PLATFORM=""
if [[ "$HOST_ARCH" == "arm64" || "$HOST_ARCH" == "aarch64" ]]; then
    LOCAL_PULL_PLATFORM="linux/amd64"
fi

# Command line options
OPT_DRY_RUN=false
OPT_VERBOSE=false
OPT_YES=false
OPT_ALL=false
OPT_CLEANUP=false
OPT_NO_BACKUP=false
OPT_WAIT_HEALTHY=false
OPT_TIMEOUT=60
OPT_ROLLBACK=false
OPT_NO_LOGS=false
OPT_FORCE=false
OPT_PARALLEL=true
OPT_LIST=false

# Service list to deploy
DEPLOY_SERVICES=()
LAST_BACKUP_NAME=""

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
SEARCH="🔍"
SHIELD="🛡️"
PAUSE="⏸️"
TRASH="🗑️"
DOWNLOAD="📥"
FOLDER="📂"
SAVE="💾"
DOCUMENT="📝"

# ═══════════════════════════════════════════════════════════════════════════════
# Service Definitions
# ═══════════════════════════════════════════════════════════════════════════════

# Format: service-name="port:compose-path:env-path:dependencies"
# Bash 3.2 on macOS doesn't support associative arrays, so use parallel arrays.
SERVICE_KEYS=(
    identity-service
    otp-service
    notification-service
    customer-service
    catalog-service
    basket-service
    order-service
    invoice-service
    payment-service
    gateway
    sepidar-gateway
)

SERVICE_DATA=(
    "5270:IdentityService/docker-compose.yml:IdentityService/IdentityService.Api/.env::identityservice"
    "5254:OTPService/docker-compose.yml:OTPService/OTPService.Api/.env:identity-service:otpservice"
    "5260:NotificationService/docker-compose.yml:NotificationService/NotificationService.Api/.env::notificationservice"
    "5265:CustomerService/docker-compose.yml:CustomerService/CustomerService.Api/.env:identity-service,sepidar-gateway:customerservice"
    "5267:CatalogService/docker-compose.yml:CatalogService/CatalogService.Api/.env:identity-service,sepidar-gateway:catalogservice"
    "5269:BasketService/docker-compose.yml:BasketService/BasketService.Api/.env:identity-service,catalog-service,customer-service:basketservice"
    "5271:OrderService/docker-compose.yml:OrderService/OrderService.Api/.env:identity-service,customer-service,sepidar-gateway:orderservice"
    "5272:InvoiceService/docker-compose.yml:InvoiceService/InvoiceService.Api/.env:identity-service,order-service,sepidar-gateway:invoiceservice"
    "5273:PaymentService/docker-compose.yml:PaymentService/PaymentService.Api/.env:identity-service,basket-service,order-service:paymentservice"
    "5280:Gateway/docker-compose.yml:Gateway/Gateway.Api/.env:identity-service,catalog-service,basket-service,order-service,customer-service,payment-service:gateway"
    "5090:SepidarGateway/docker-compose.yml:SepidarGateway/SepidarGateway.Api/.env:identity-service:sepidargateway"
)

DEPLOYMENT_TIME_SERVICES=()
DEPLOYMENT_TIME_VALUES=()

# ═══════════════════════════════════════════════════════════════════════════════
# Utility Functions
# ═══════════════════════════════════════════════════════════════════════════════

log() {
    echo -e "$@"
}

log_info() {
    log "${CYAN}${INFO}${NC} $@"
}

log_success() {
    log "${GREEN}${CHECK}${NC} $@"
}

log_error() {
    log "${RED}${CROSS}${NC} $@" >&2
}

log_warn() {
    log "${YELLOW}${WARN}${NC} $@"
}

error_exit() {
    log_error "$1"
    exit 1
}

run_command() {
    local cmd="$1"
    local description="$2"
    local status=0
    local output=""

    if [[ "$OPT_VERBOSE" == "true" ]]; then
        log "${GRAY}$ $cmd${NC}"
    fi

    if [[ "$OPT_DRY_RUN" == "true" ]]; then
        log "${BLUE}[DRY-RUN]${NC} $description"
        return 0
    fi

    if [[ "$OPT_VERBOSE" == "true" ]]; then
        eval "$cmd"
        status=$?
    else
        output=$(eval "$cmd" 2>&1)
        status=$?
    fi

    if [[ $status -ne 0 ]]; then
        log_error "Command failed: $description"
        if [[ -n "$output" ]]; then
            log_error "$output"
        fi
        exit $status
    fi
}

confirm() {
    if [[ "$OPT_YES" == "true" ]]; then
        return 0
    fi

    local prompt="$1"
    read -p "$(echo -e "${YELLOW}${WARN}${NC} $prompt [y/N]: ")" -n 1 -r
    echo
    [[ $REPLY =~ ^[Yy]$ ]]
}

# Check if a list contains a value
list_contains() {
    local needle="$1"
    shift
    local item
    for item in "$@"; do
        if [[ "$item" == "$needle" ]]; then
            return 0
        fi
    done
    return 1
}

normalize_digits() {
    echo "$1" | sed 'y/۰۱۲۳۴۵۶۷۸۹٠١٢٣٤٥٦٧٨٩/01234567890123456789/'
}

is_remote_target() {
    [[ "$DEPLOY_TARGET" == "remote" ]]
}

is_local_source() {
    [[ "$DEPLOY_MODE" == "local" ]]
}

# Get service metadata from parallel arrays
get_service_data() {
    local service_key="$1"
    local i
    for i in "${!SERVICE_KEYS[@]}"; do
        if [[ "${SERVICE_KEYS[$i]}" == "$service_key" ]]; then
            echo "${SERVICE_DATA[$i]}"
            return 0
        fi
    done
    return 1
}

service_exists() {
    get_service_data "$1" > /dev/null 2>&1
}

record_deployment_time() {
    DEPLOYMENT_TIME_SERVICES+=("$1")
    DEPLOYMENT_TIME_VALUES+=("$2")
}

resolve_relative_path() {
    local base_dir="$1"
    local path="$2"
    local resolved

    if [[ -z "$path" ]]; then
        return 1
    fi

    resolved=$(cd "$base_dir" && cd "$(dirname "$path")" && pwd -P)/$(basename "$path")
    if [[ "$resolved" != "$PROJECT_ROOT"* ]]; then
        return 1
    fi

    echo "${resolved#$PROJECT_ROOT/}"
}

read_env_files_from_compose() {
    local compose_file="$1"
    awk '
        $1 == "env_file:" {in_env=1; next}
        in_env && $1 == "-" {print $2; next}
        in_env && $1 !~ /^-/ {in_env=0}
    ' "$compose_file"
}

sync_local_compose_files() {
    local services=("$@")
    local sync_paths=()

    if ! is_remote_target; then
        return 0
    fi

    if [[ ${#services[@]} -eq 0 ]]; then
        return 0
    fi

    log ""
    log "${GEAR} Syncing local compose files to remote..."

    local service
    for service in "${services[@]}"; do
        local service_info
        service_info=$(parse_service "$service") || error_exit "Unknown service: $service"

        local compose_path
        compose_path=$(echo "$service_info" | cut -d'|' -f2)
        local env_path
        env_path=$(echo "$service_info" | cut -d'|' -f3)

        local compose_file="$PROJECT_ROOT/$compose_path"
        if [[ ! -f "$compose_file" ]]; then
            error_exit "Compose file not found: $compose_path"
        fi

        if ! list_contains "$compose_path" "${sync_paths[@]}"; then
            sync_paths+=("$compose_path")
        fi

        if [[ -n "$env_path" && -f "$PROJECT_ROOT/$env_path" ]]; then
            if ! list_contains "$env_path" "${sync_paths[@]}"; then
                sync_paths+=("$env_path")
            fi

            local appsettings_path
            appsettings_path="$(dirname "$env_path")/appsettings.json"
            if [[ -f "$PROJECT_ROOT/$appsettings_path" ]]; then
                if ! list_contains "$appsettings_path" "${sync_paths[@]}"; then
                    sync_paths+=("$appsettings_path")
                fi
            fi
        else
            log_warn "Env file not found for $service: $env_path"
        fi

        local compose_dir="$PROJECT_ROOT/$(dirname "$compose_path")"
        local env_file
        while IFS= read -r env_file; do
            env_file="${env_file%\"}"
            env_file="${env_file#\"}"
            if [[ -z "$env_file" ]]; then
                continue
            fi

            local resolved
            resolved=$(resolve_relative_path "$compose_dir" "$env_file" || true)
            if [[ -n "$resolved" && -f "$PROJECT_ROOT/$resolved" ]]; then
                if ! list_contains "$resolved" "${sync_paths[@]}"; then
                    sync_paths+=("$resolved")
                fi
            fi
        done < <(read_env_files_from_compose "$compose_file")
    done

    if [[ ${#sync_paths[@]} -eq 0 ]]; then
        log_warn "No compose files found to sync"
        return 0
    fi

    if [[ "$OPT_DRY_RUN" == "true" ]]; then
        log "${BLUE}[DRY-RUN]${NC} Sync compose files to remote: ${sync_paths[*]}"
        return 0
    fi

    local tar_args=""
    local path
    for path in "${sync_paths[@]}"; do
        tar_args="$tar_args '$path'"
    done

    run_command "ssh -i '$DEPLOY_SSH_KEY' '$DEPLOY_USER@$DEPLOY_SERVER' \"mkdir -p '$DEPLOY_COMPOSE_DIR'\"" \
        "Ensure remote compose directory"

    run_command "tar -czf - -C '$PROJECT_ROOT' $tar_args | ssh -i '$DEPLOY_SSH_KEY' '$DEPLOY_USER@$DEPLOY_SERVER' \"tar -xzf - -C '$DEPLOY_COMPOSE_DIR'\"" \
        "Sync compose files to remote"

    log_success "Local compose files synced to remote"
}

compose_file_exists() {
    local base_dir="$1"
    local file_path="$2"
    if is_remote_target; then
        ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" \
            "test -f '$base_dir/$file_path'" > /dev/null 2>&1
    else
        [[ -f "$base_dir/$file_path" ]]
    fi
}

generate_stub_content() {
    echo "services:"
    echo "  postgres:"
    echo "    image: postgres:16-alpine"
    echo "  redis:"
    echo "    image: redis:alpine"
    local service_key
    for service_key in "${SERVICE_KEYS[@]}"; do
        local info
        info=$(parse_service "$service_key") || continue
        local compose_service
        compose_service=$(echo "$info" | cut -d'|' -f5)
        if [[ -z "$compose_service" ]]; then
            continue
        fi
        if [[ "$compose_service" == "postgres" || "$compose_service" == "redis" ]]; then
            continue
        fi
        echo "  $compose_service:"
        echo "    image: busybox"
    done
}

ensure_dependency_stub() {
    local target_dir="$1"
    local stub_path="$target_dir/$STUB_COMPOSE_FILE"
    local content
    content=$(generate_stub_content)

    if is_remote_target; then
        ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" \
            "cat > '$stub_path' <<'EOF'
$content
EOF" > /dev/null 2>&1
    else
        printf "%s\n" "$content" > "$stub_path"
    fi
}

cleanup_dependency_stub() {
    local target_dir="$1"
    local stub_path="$target_dir/$STUB_COMPOSE_FILE"
    if is_remote_target; then
        ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" \
            "rm -f '$stub_path'" > /dev/null 2>&1 || true
    else
        rm -f "$stub_path" > /dev/null 2>&1 || true
    fi
}

resolve_remote_compose_dir() {
    if ! is_remote_target; then
        return 0
    fi

    if is_local_source && [[ "$DEPLOY_COMPOSE_DIR_IS_SET" == "false" ]] && [[ "$DEPLOY_COMPOSE_DIR" == "$DEPLOY_COMPOSE_DIR_DEFAULT" ]]; then
        DEPLOY_COMPOSE_DIR="/home/$DEPLOY_USER/onlineshop"
    fi

    if ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" "test -d '$DEPLOY_COMPOSE_DIR'" > /dev/null 2>&1; then
        return 0
    fi

    if is_local_source; then
        if ! ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" "mkdir -p '$DEPLOY_COMPOSE_DIR'"; then
            error_exit "Failed to create remote compose directory: $DEPLOY_COMPOSE_DIR (set DEPLOY_COMPOSE_DIR to a writable path)."
        fi
        log_info "Created remote compose directory: $DEPLOY_COMPOSE_DIR"
        return 0
    fi

    local candidates=(
        "/home/$DEPLOY_USER/workspace/projects/OnlineShop"
        "/home/$DEPLOY_USER/workspace/projects/nik-plus"
        "/home/$DEPLOY_USER/workspace/docker/nik-plus"
    )

    local candidate
    for candidate in "${candidates[@]}"; do
        if ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" "test -f '$candidate/docker-compose.yml'" > /dev/null 2>&1; then
            DEPLOY_COMPOSE_DIR="$candidate"
            log_info "Using remote compose directory: $DEPLOY_COMPOSE_DIR"
            return 0
        fi
    done

    error_exit "Remote compose directory not found. Set DEPLOY_COMPOSE_DIR to the correct path."
}

# Parse service metadata
parse_service() {
    local service_key="$1"
    local service_data
    service_data=$(get_service_data "$service_key") || return 1

    if [[ -z "$service_data" ]]; then
        return 1
    fi

    IFS=':' read -r port compose env deps compose_service <<< "$service_data"
    echo "$port|$compose|$env|$deps|$compose_service"
}

# Get service version from .env file
get_service_version() {
    local service="$1"
    local service_info=$(parse_service "$service")

    if [[ -z "$service_info" ]]; then
        echo "latest"
        return
    fi

    local env_path=$(echo "$service_info" | cut -d'|' -f3)
    local env_file=""

    if is_local_source; then
        env_file="$PROJECT_ROOT/$env_path"
        if [[ ! -f "$env_file" ]]; then
            echo "latest"
            return
        fi

        # Extract version - look for *_APP_VERSION
        local version=$(grep "_APP_VERSION=" "$env_file" | head -1 | cut -d'=' -f2 | tr -d '"' | tr -d "'")
        echo "${version:-latest}"
        return
    fi

    if ! is_remote_target; then
        echo "latest"
        return
    fi

    env_file="$DEPLOY_COMPOSE_DIR/$env_path"
    local version
    version=$(ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" \
        "test -f '$env_file' && grep '_APP_VERSION=' '$env_file' | head -1 | cut -d'=' -f2 | tr -d '\r'")
    echo "${version:-latest}"
}

# Get service dependencies
get_service_deps() {
    local service="$1"
    local service_info=$(parse_service "$service")

    if [[ -z "$service_info" ]]; then
        echo ""
        return
    fi

    local deps=$(echo "$service_info" | cut -d'|' -f4)
    echo "$deps"
}

# Check if service is running
is_service_running() {
    local service="$1"

    if is_remote_target; then
        ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" \
            "docker ps --format '{{.Names}}'" 2>/dev/null | grep -q "^$service$"
    else
        docker ps --format '{{.Names}}' 2>/dev/null | grep -q "^$service$"
    fi
}

# ═══════════════════════════════════════════════════════════════════════════════
# Dependency Resolution
# ═══════════════════════════════════════════════════════════════════════════════

# Build dependency layers for parallel deployment
build_dependency_layers() {
    local services=("$@")
    local processed=()
    local -a layers
    local layer_num=0

    while [[ ${#processed[@]} -lt ${#services[@]} ]]; do
        local layer_services=()

        for service in "${services[@]}"; do
            # Skip if already processed
            if list_contains "$service" "${processed[@]}"; then
                continue
            fi

            # Get dependencies
            local deps=$(get_service_deps "$service")
            local deps_met=true

            if [[ -n "$deps" ]]; then
                IFS=',' read -ra dep_array <<< "$deps"
                for dep in "${dep_array[@]}"; do
                    # Check if dependency is processed or running
                    if list_contains "$dep" "${processed[@]}"; then
                        continue
                    fi
                    # If dependency isn't part of this deploy batch, don't block
                    if ! list_contains "$dep" "${services[@]}"; then
                        continue
                    fi
                    if ! is_service_running "$dep"; then
                        deps_met=false
                        break
                    fi
                done
            fi

            if [[ "$deps_met" == "true" ]]; then
                layer_services+=("$service")
                processed+=("$service")
            fi
        done

        if [[ ${#layer_services[@]} -eq 0 ]]; then
            # No progress - fallback to deploy remaining services in one layer
            local remaining=()
            local pending
            for pending in "${services[@]}"; do
                if ! list_contains "$pending" "${processed[@]}"; then
                    remaining+=("$pending")
                fi
            done
            log_warn "Cannot resolve dependencies. Deploying remaining services together: ${remaining[*]}"
            layer_services=("${remaining[@]}")
            processed+=("${remaining[@]}")
        fi

        layers[$layer_num]="${layer_services[*]}"
        ((layer_num+=1))
    done

    # Output layers
    for i in "${!layers[@]}"; do
        echo "LAYER_$i:${layers[$i]}"
    done
}

# ═══════════════════════════════════════════════════════════════════════════════
# Image Verification
# ═══════════════════════════════════════════════════════════════════════════════

verify_image_exists() {
    local service="$1"
    local version="$2"
    local image="$DEPLOY_REGISTRY/$service:$version"

    if [[ "$OPT_DRY_RUN" == "true" ]]; then
        return 0
    fi

    if is_remote_target; then
        if ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" \
            "docker pull $image" > /dev/null 2>&1; then
            return 0
        fi
        return 1
    fi

    if docker manifest inspect "$image" > /dev/null 2>&1; then
        return 0
    fi

    if [[ -n "$LOCAL_PULL_PLATFORM" ]]; then
        if docker pull --platform "$LOCAL_PULL_PLATFORM" "$image" > /dev/null 2>&1; then
            return 0
        fi
    else
        if docker pull "$image" > /dev/null 2>&1; then
            return 0
        fi
    fi

    return 1
}

# ═══════════════════════════════════════════════════════════════════════════════
# Backup Management
# ═══════════════════════════════════════════════════════════════════════════════

create_backup() {
    LAST_BACKUP_NAME=""
    if [[ "$OPT_NO_BACKUP" == "true" ]]; then
        return 0
    fi

    local timestamp=$(date +%Y%m%d-%H%M%S)
    local backup_name="backup-$timestamp"

    log "${SHIELD} Creating backup..."

    if is_remote_target; then
        local compose_file="$DEPLOY_COMPOSE_DIR/docker-compose.yml"
        if ! ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" "test -f '$compose_file'" > /dev/null 2>&1; then
            log_warn "Root compose file not found on remote. Skipping backup."
            return 0
        fi

        local backup_dir="$DEPLOY_COMPOSE_DIR/backups"
        run_command "ssh -i '$DEPLOY_SSH_KEY' '$DEPLOY_USER@$DEPLOY_SERVER' \"mkdir -p '$backup_dir'\"" \
            "Create backup directory on remote"

        run_command "ssh -i '$DEPLOY_SSH_KEY' '$DEPLOY_USER@$DEPLOY_SERVER' \
            \"cd '$DEPLOY_COMPOSE_DIR' && docker compose config > '$backup_dir/$backup_name.yml'\"" \
            "Save current compose configuration"
    else
        if [[ ! -f "$PROJECT_ROOT/docker-compose.yml" ]]; then
            log_warn "Root compose file not found locally. Skipping backup."
            return 0
        fi

        local backup_dir="$PROJECT_ROOT/backups"
        mkdir -p "$backup_dir"
        run_command "cd '$PROJECT_ROOT' && docker compose config > '$backup_dir/$backup_name.yml'" \
            "Save current compose configuration"
    fi

    log_success "Backup created: $backup_name"

    # Cleanup old backups (keep last 2)
    cleanup_old_backups "$backup_dir"

    LAST_BACKUP_NAME="$backup_name"
    return 0
}

cleanup_old_backups() {
    local backup_dir="$1"

    if is_remote_target; then
        local backups=$(ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" \
            "ls -t $backup_dir/backup-*.yml 2>/dev/null || true")
    else
        local backups=$(ls -t "$backup_dir"/backup-*.yml 2>/dev/null || true)
    fi

    local count=0
    while IFS= read -r backup; do
        ((count+=1))
        if [[ $count -gt 2 ]]; then
            if is_remote_target; then
                run_command "ssh -i '$DEPLOY_SSH_KEY' '$DEPLOY_USER@$DEPLOY_SERVER' \"rm -f '$backup'\"" \
                    "Remove old backup"
            else
                run_command "rm -f '$backup'" "Remove old backup"
            fi
            log_info "Removed old backup: $(basename "$backup")"
        fi
    done <<< "$backups"
}

# ═══════════════════════════════════════════════════════════════════════════════
# TO BE CONTINUED IN NEXT MESSAGE (file too large)
# ═══════════════════════════════════════════════════════════════════════════════
# ═══════════════════════════════════════════════════════════════════════════════
# Service Deployment
# ═══════════════════════════════════════════════════════════════════════════════

deploy_service() {
    local service="$1"
    local version="$2"
    local start_time=$(date +%s)
    local service_info
    service_info=$(parse_service "$service") || error_exit "Unknown service: $service"
    local compose_path
    compose_path=$(echo "$service_info" | cut -d'|' -f2)
    local env_path
    env_path=$(echo "$service_info" | cut -d'|' -f3)
    local compose_service
    compose_service=$(echo "$service_info" | cut -d'|' -f5)
    if [[ -z "$compose_service" ]]; then
        compose_service="$service"
    fi
    local service_dir=""
    if is_remote_target; then
        service_dir="$DEPLOY_COMPOSE_DIR/${compose_path%/*}"
    else
        service_dir="$PROJECT_ROOT/${compose_path%/*}"
    fi
    ensure_dependency_stub "$service_dir"
    local compose_args=""
    if compose_file_exists "$service_dir" "$STUB_COMPOSE_FILE"; then
        compose_args="$compose_args -f $STUB_COMPOSE_FILE"
    fi
    if ! compose_file_exists "$service_dir" "docker-compose.yml"; then
        error_exit "Compose file not found for $service: $service_dir/docker-compose.yml"
    fi
    compose_args="$compose_args -f docker-compose.yml"
    local version_key=""
    local env_file_local="$PROJECT_ROOT/$env_path"
    if [[ -f "$env_file_local" ]]; then
        version_key=$(grep -m1 "_APP_VERSION=" "$env_file_local" | cut -d'=' -f1)
    fi
    local version_env=""
    if [[ -n "$version_key" ]]; then
        version_env="$version_key=$version"
    fi

    log ""
    log "${DOCKER} Deploying $service..."
    log "   ────────────────────────────────────────"

    # Stop service
    log "   ${PAUSE} Stopping $service..."
    if is_remote_target; then
        run_command "ssh -i '$DEPLOY_SSH_KEY' '$DEPLOY_USER@$DEPLOY_SERVER' \
            \"cd '$service_dir' && $version_env docker compose $compose_args stop $compose_service\"" \
            "Stop $service on remote"
    else
        run_command "cd '$service_dir' && $version_env docker compose $compose_args stop $compose_service" \
            "Stop $service locally"
    fi
    log_success "Stopped in $(($(date +%s) - start_time))s"

    # Remove container
    log "   ${TRASH} Removing container..."
    if is_remote_target; then
        run_command "ssh -i '$DEPLOY_SSH_KEY' '$DEPLOY_USER@$DEPLOY_SERVER' \
            \"cd '$service_dir' && $version_env docker compose $compose_args rm -f $compose_service\"" \
            "Remove $service container on remote"
    else
        run_command "cd '$service_dir' && $version_env docker compose $compose_args rm -f $compose_service" \
            "Remove $service container locally"
    fi
    log_success "Removed"

    if is_remote_target; then
        run_command "ssh -i '$DEPLOY_SSH_KEY' '$DEPLOY_USER@$DEPLOY_SERVER' \
            \"docker rm -f '$service' >/dev/null 2>&1 || true\"" \
            "Ensure named container removed for $service (remote)"
    else
        run_command "docker rm -f '$service' >/dev/null 2>&1 || true" \
            "Ensure named container removed for $service (local)"
    fi

    # Pull image
    local image="$DEPLOY_REGISTRY/$service:$version"
    log "   ${DOWNLOAD} Pulling $image..."
    
    local pull_start=$(date +%s)
    if is_remote_target; then
        run_command "ssh -i '$DEPLOY_SSH_KEY' '$DEPLOY_USER@$DEPLOY_SERVER' \
            \"docker pull '$image'\"" \
            "Pull $image on remote"
    else
        local pull_flags=""
        if [[ -n "$LOCAL_PULL_PLATFORM" ]]; then
            pull_flags="--platform $LOCAL_PULL_PLATFORM"
        fi
        run_command "docker pull $pull_flags $image" \
            "Pull $image locally"
    fi
    log_success "Pulled in $(($(date +%s) - pull_start))s"

    # Start service
    log "   ${ROCKET} Starting $service..."
    local up_start=$(date +%s)
    if is_remote_target; then
        run_command "ssh -i '$DEPLOY_SSH_KEY' '$DEPLOY_USER@$DEPLOY_SERVER' \
            \"cd '$service_dir' && $version_env docker compose $compose_args up -d --no-deps $compose_service\"" \
            "Start $service on remote"
    else
        run_command "cd '$service_dir' && $version_env docker compose $compose_args up -d --no-deps $compose_service" \
            "Start $service locally"
    fi
    log_success "Started in $(($(date +%s) - up_start))s"

    # Collect logs
    if [[ "$OPT_NO_LOGS" != "true" ]]; then
        collect_service_logs "$service"
    fi

    # Cleanup old images
    if [[ "$OPT_CLEANUP" == "true" ]]; then
        log "   ${TRASH} Cleaning up old images..."
        if is_remote_target; then
            run_command "ssh -i '$DEPLOY_SSH_KEY' '$DEPLOY_USER@$DEPLOY_SERVER' \
                'docker image prune -f'" \
                "Cleanup old images on remote"
        else
            run_command "docker image prune -f" \
                "Cleanup old images locally"
        fi
        log_success "Cleaned up"
    fi

    cleanup_dependency_stub "$service_dir"

    local duration=$(($(date +%s) - start_time))
    echo "${service}:${duration}" # Return service:duration for summary
}

# ═══════════════════════════════════════════════════════════════════════════════
# Log Collection
# ═══════════════════════════════════════════════════════════════════════════════

collect_service_logs() {
    local service="$1"
    local timestamp=$(date +%Y%m%d-%H%M%S)

    log "   ${DOCUMENT} Collecting logs (100 lines)..."

    if is_remote_target; then
        local log_dir="$DEPLOY_COMPOSE_DIR/logs/deploy-$timestamp"
        run_command "ssh -i '$DEPLOY_SSH_KEY' '$DEPLOY_USER@$DEPLOY_SERVER' \
            \"mkdir -p '$log_dir'\"" \
            "Create log directory on remote"

        run_command "ssh -i '$DEPLOY_SSH_KEY' '$DEPLOY_USER@$DEPLOY_SERVER' \
            \"docker logs --tail=100 '$service' > '$log_dir/$service.log'\"" \
            "Collect logs for $service"

        log_success "Logs saved to $log_dir/$service.log (remote)"
    else
        local log_dir="$PROJECT_ROOT/logs/deploy-$timestamp"
        mkdir -p "$log_dir"

        run_command "docker logs --tail=100 $service > '$log_dir/$service.log'" \
            "Collect logs for $service"

        log_success "Logs saved to $log_dir/$service.log"
    fi
}

# ═══════════════════════════════════════════════════════════════════════════════
# Mode Selection
# ═══════════════════════════════════════════════════════════════════════════════

select_deployment_mode() {
    if [[ -n "$DEPLOY_MODE" ]]; then
        if [[ -z "$DEPLOY_TARGET" ]]; then
            DEPLOY_TARGET="remote"
        fi
        return 0
    fi

    log ""
    log "${SEARCH} Deployment Mode Selection:"
    log "   [1] Local  - Sync local compose files and deploy on remote server ($DEPLOY_SERVER)"
    log "   [2] Remote - Use remote compose files on server ($DEPLOY_SERVER)"
    log ""

    read -p "Select mode [1-2]: " -n 1 -r
    echo

    local choice
    choice=$(normalize_digits "$REPLY")
    case $choice in
        1)
            DEPLOY_MODE="local"
            DEPLOY_TARGET="remote"
            ;;
        2)
            DEPLOY_MODE="remote"
            DEPLOY_TARGET="remote"
            ;;
        *)
            error_exit "Invalid selection. Please choose 1 or 2."
            ;;
    esac

    log_success "Selected mode: $DEPLOY_MODE (target: $DEPLOY_TARGET)"
}

# ═══════════════════════════════════════════════════════════════════════════════
# Pre-Deployment Checks
# ═══════════════════════════════════════════════════════════════════════════════

pre_deployment_checks() {
    log ""
    log "${SEARCH} Pre-deployment Verification:"

    # Check Docker daemon
    if is_remote_target; then
        if ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" "docker info" > /dev/null 2>&1; then
            log_success "Docker daemon running (remote)"
        else
            error_exit "Docker daemon not running on remote server"
        fi
    else
        if docker info > /dev/null 2>&1; then
            log_success "Docker daemon running (local)"
        else
            error_exit "Docker daemon not running locally"
        fi
    fi

    # Check registry accessibility
    if is_remote_target; then
        if ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" \
            "docker pull $DEPLOY_REGISTRY/hello-world:latest > /dev/null 2>&1"; then
            log_success "Registry accessible (remote)"
            ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" \
                "docker rmi $DEPLOY_REGISTRY/hello-world:latest > /dev/null 2>&1" || true
        else
            log_warn "Registry might not be accessible from remote (continuing anyway)"
        fi
    else
        if docker pull ${LOCAL_PULL_PLATFORM:+--platform "$LOCAL_PULL_PLATFORM"} "$DEPLOY_REGISTRY/hello-world:latest" > /dev/null 2>&1; then
            log_success "Registry accessible"
            docker rmi "$DEPLOY_REGISTRY/hello-world:latest" > /dev/null 2>&1 || true
        else
            log_warn "Registry might not be accessible (continuing anyway)"
        fi
    fi

    if is_local_source; then
        sync_local_compose_files "${DEPLOY_SERVICES[@]}"
    fi

    # Verify images exist
    local all_images_found=true
    for service in "${DEPLOY_SERVICES[@]}"; do
        local version=$(get_service_version "$service")
        if verify_image_exists "$service" "$version"; then
            log_success "Image $service:$version found"
        else
            log_error "Image $service:$version not found in registry"
            all_images_found=false
        fi
    done

    if [[ "$all_images_found" == "false" ]] && [[ "$OPT_FORCE" != "true" ]]; then
        error_exit "Some images not found. Build and push them first, or use --force to continue."
    fi
}

# ═══════════════════════════════════════════════════════════════════════════════
# Main Deployment Logic
# ═══════════════════════════════════════════════════════════════════════════════

deploy_all_services() {
    local services=("${DEPLOY_SERVICES[@]}")
    local total_start=$(date +%s)
    local success_count=0
    local fail_count=0

    DEPLOYMENT_TIME_SERVICES=()
    DEPLOYMENT_TIME_VALUES=()

    # Build dependency layers
    log ""
    log "${GEAR} Resolving dependencies..."
    local layers
    layers=$(build_dependency_layers "${services[@]}")
    local resolve_status=$?
    if [[ $resolve_status -ne 0 ]]; then
        error_exit "Failed to resolve service dependencies"
    fi

    # Show deployment plan
    log ""
    log "${PACKAGE} Deployment Plan:"
    local layer_count=0
    while IFS=':' read -r layer_key layer_services; do
        local num=$(echo "$layer_key" | cut -d'_' -f2)
        log "   └─ Layer $((num + 1)): $layer_services $([ "$OPT_PARALLEL" == "true" ] && echo "(parallel)" || echo "(sequential)")"
        ((layer_count+=1))
    done <<< "$layers"

    log ""
    if ! confirm "Ready to deploy ${#services[@]} service(s) in $layer_count layer(s). Continue?"; then
        log_warn "Deployment cancelled by user"
        exit 0
    fi

    # Deploy layer by layer
    while IFS=':' read -r layer_key layer_services; do
        local num=$(echo "$layer_key" | cut -d'_' -f2)
        local service_array=($layer_services)
        local layer_service_count=${#service_array[@]}

        log ""
        log "${ROCKET} Deploying Layer $((num + 1)) ($layer_service_count service(s), $([ "$OPT_PARALLEL" == "true" ] && echo "parallel" || echo "sequential"))..."

        if [[ "$OPT_PARALLEL" == "true" ]] && [[ $layer_service_count -gt 1 ]]; then
            # Parallel deployment
            local pids=()
            local temp_dir=$(mktemp -d)

            for service in ${service_array[@]}; do
                local version=$(get_service_version "$service")
                (
                    result=$(deploy_service "$service" "$version")
                    echo "$result" > "$temp_dir/$service.result"
                ) &
                pids+=($!)
            done

            # Wait for all parallel deployments
            for pid in "${pids[@]}"; do
                wait $pid
                if [[ $? -eq 0 ]]; then
                    ((success_count+=1))
                else
                    ((fail_count+=1))
                fi
            done

            # Collect results
            for service in ${service_array[@]}; do
                if [[ -f "$temp_dir/$service.result" ]]; then
                    local result=$(cat "$temp_dir/$service.result")
                    local duration=$(echo "$result" | cut -d':' -f2)
                    record_deployment_time "$service" "$duration"
                fi
            done

            rm -rf "$temp_dir"
        else
            # Sequential deployment
            for service in ${service_array[@]}; do
                local version=$(get_service_version "$service")
                local result=$(deploy_service "$service" "$version")

                if [[ $? -eq 0 ]]; then
                    ((success_count+=1))
                    local duration=$(echo "$result" | cut -d':' -f2)
                    record_deployment_time "$service" "$duration"
                else
                    ((fail_count+=1))
                fi
            done
        fi
    done <<< "$layers"

    # Show summary
    local total_duration=$(($(date +%s) - total_start))
    show_deployment_summary "$success_count" "$fail_count" "$total_duration"
}

show_deployment_summary() {
    local success=$1
    local failed=$2
    local duration=$3

    log ""
    log "╔══════════════════════════════════════════════════════════════════╗"
    log "║                      Deployment Summary                          ║"
    log "╚══════════════════════════════════════════════════════════════════╝"
    log ""
    log "   SERVICE            STATUS       VERSION      DURATION"
    log "   ──────────────────────────────────────────────────────────"

    local i
    for i in "${!DEPLOYMENT_TIME_SERVICES[@]}"; do
        local service="${DEPLOYMENT_TIME_SERVICES[$i]}"
        local time="${DEPLOYMENT_TIME_VALUES[$i]}"
        local version=$(get_service_version "$service")
        printf "   %-18s ${GREEN}✓ Success${NC}   %-12s %ss\n" "$service" "$version" "$time"
    done

    log ""
    log "   ${CLOCK} Total time: ${duration}s"
    log "   ${STAR} Success: $success  ${CROSS} Failed: $failed"
    log ""

    if is_remote_target; then
        log "   ${FOLDER} Logs:   $DEPLOY_COMPOSE_DIR/logs/deploy-$(date +%Y%m%d-%H%M%S)/ (remote)"
    else
        log "   ${FOLDER} Logs:   $PROJECT_ROOT/logs/deploy-$(date +%Y%m%d-%H%M%S)/"
    fi

    log ""
    if [[ $failed -eq 0 ]]; then
        log_success "Deployment completed successfully!"
    else
        log_error "Deployment completed with $failed failure(s)"
        exit 1
    fi
}

# ═══════════════════════════════════════════════════════════════════════════════
# Rollback Function
# ═══════════════════════════════════════════════════════════════════════════════

rollback_deployment() {
    log ""
    log "${SHIELD} Rolling back to previous deployment..."

    if is_remote_target; then
        local backup_dir="$DEPLOY_COMPOSE_DIR/backups"
        local latest_backup=$(ssh -i "$DEPLOY_SSH_KEY" "$DEPLOY_USER@$DEPLOY_SERVER" \
            "ls -t $backup_dir/backup-*.yml 2>/dev/null | head -1")

        if [[ -z "$latest_backup" ]]; then
            error_exit "No backup found for rollback"
        fi

        log_info "Using backup: $(basename "$latest_backup")"

        run_command "ssh -i '$DEPLOY_SSH_KEY' '$DEPLOY_USER@$DEPLOY_SERVER' \
            \"cd '$DEPLOY_COMPOSE_DIR' && docker compose -f '$latest_backup' up -d\"" \
            "Restore from backup on remote"
    else
        local backup_dir="$PROJECT_ROOT/backups"
        local latest_backup=$(ls -t "$backup_dir"/backup-*.yml 2>/dev/null | head -1)

        if [[ -z "$latest_backup" ]]; then
            error_exit "No backup found for rollback"
        fi

        log_info "Using backup: $(basename "$latest_backup")"

        run_command "cd '$PROJECT_ROOT' && docker compose -f '$latest_backup' up -d" \
            "Restore from backup locally"
    fi

    log_success "Rollback completed successfully"
}

# ═══════════════════════════════════════════════════════════════════════════════
# List Services
# ═══════════════════════════════════════════════════════════════════════════════

list_services() {
    log ""
    log "╔══════════════════════════════════════════════════════════════════╗"
    log "║                    Available Services                            ║"
    log "╚══════════════════════════════════════════════════════════════════╝"
    log ""
    log "   SERVICE              VERSION      STATUS       PORT"
    log "   ─────────────────────────────────────────────────────────────"

    for service in "${SERVICE_KEYS[@]}"; do
        local version=$(get_service_version "$service")
        local service_info=$(parse_service "$service")
        local port=$(echo "$service_info" | cut -d'|' -f1)

        local status="Stopped"
        if is_service_running "$service"; then
            status="${GREEN}Running${NC}"
        fi

        printf "   %-20s %-12s %-12s %s\n" "$service" "$version" "$(echo -e "$status")" "$port"
    done

    log ""
}

# ═══════════════════════════════════════════════════════════════════════════════
# Help Function
# ═══════════════════════════════════════════════════════════════════════════════

show_help() {
    cat << EOF
╔══════════════════════════════════════════════════════════════════════════════╗
║                    OnlineShop - Docker Deploy Tool                           ║
╚══════════════════════════════════════════════════════════════════════════════╝

Deploy microservices to a remote Docker Compose environment using local or remote compose sources

Usage: ./deploy.sh [options] [service...]

Options:
  -h, --help              Show this help message
  -l, --list              List available services with current status
  -d, --dry-run           Show deployment plan without executing
  -v, --verbose           Show detailed output
  -y, --yes               Non-interactive mode (no prompts)
  -s, --server HOST       Server address (default: $DEPLOY_SERVER)
  -u, --user USER         SSH user (default: $DEPLOY_USER)
  -k, --key PATH          SSH key path (default: $DEPLOY_SSH_KEY)
  -r, --registry REG      Registry address (default: $DEPLOY_REGISTRY)
  --all                   Deploy all services
  --local                 Sync local compose files and deploy on remote server
  --remote                Deploy using compose files already on remote server
  --cleanup               Remove old images after deployment
  --no-backup             Skip backup creation (not recommended)
  --wait-healthy          Wait for health checks after deployment
  --timeout SECONDS       Health check timeout (default: 60)
  --rollback              Rollback to previous deployment
  --no-logs               Don't collect service logs
  --force                 Force deployment even if images unchanged
  --parallel              Deploy independent services in parallel (default)
  --sequential            Deploy all services sequentially

Examples:
  # Deploy all services (interactive mode selection)
  ./deploy.sh --all

  # Deploy specific services using local compose files (remote target)
  ./deploy.sh --local catalog-service basket-service order-service

  # Deploy using remote compose files on server
  ./deploy.sh --all --remote -y

  # Dry-run to see what will happen
  ./deploy.sh --all --dry-run

  # Rollback to previous deployment
  ./deploy.sh --rollback

  # List all services
  ./deploy.sh --list

Services:
  identity-service, otp-service, notification-service,
  customer-service, catalog-service, basket-service,
  order-service, invoice-service, payment-service,
  gateway, sepidar-gateway

For more information, see README.md

EOF
}

# ═══════════════════════════════════════════════════════════════════════════════
# Argument Parsing
# ═══════════════════════════════════════════════════════════════════════════════

parse_arguments() {
    while [[ $# -gt 0 ]]; do
        case $1 in
            -h|--help)
                show_help
                exit 0
                ;;
            -l|--list)
                OPT_LIST=true
                shift
                ;;
            -d|--dry-run)
                OPT_DRY_RUN=true
                shift
                ;;
            -v|--verbose)
                OPT_VERBOSE=true
                shift
                ;;
            -y|--yes)
                OPT_YES=true
                shift
                ;;
            -s|--server)
                DEPLOY_SERVER="$2"
                shift 2
                ;;
            -u|--user)
                DEPLOY_USER="$2"
                shift 2
                ;;
            -k|--key)
                DEPLOY_SSH_KEY="$2"
                shift 2
                ;;
            -r|--registry)
                DEPLOY_REGISTRY="$2"
                shift 2
                ;;
            --all)
                OPT_ALL=true
                shift
                ;;
            --local)
                DEPLOY_MODE="local"
                DEPLOY_TARGET="remote"
                shift
                ;;
            --remote)
                DEPLOY_MODE="remote"
                DEPLOY_TARGET="remote"
                shift
                ;;
            --cleanup)
                OPT_CLEANUP=true
                shift
                ;;
            --no-backup)
                OPT_NO_BACKUP=true
                shift
                ;;
            --wait-healthy)
                OPT_WAIT_HEALTHY=true
                shift
                ;;
            --timeout)
                OPT_TIMEOUT="$2"
                shift 2
                ;;
            --rollback)
                OPT_ROLLBACK=true
                shift
                ;;
            --no-logs)
                OPT_NO_LOGS=true
                shift
                ;;
            --force)
                OPT_FORCE=true
                shift
                ;;
            --parallel)
                OPT_PARALLEL=true
                shift
                ;;
            --sequential)
                OPT_PARALLEL=false
                shift
                ;;
            -*)
                error_exit "Unknown option: $1"
                ;;
            *)
                # Service name
                if service_exists "$1"; then
                    DEPLOY_SERVICES+=("$1")
                else
                    error_exit "Unknown service: $1"
                fi
                shift
                ;;
        esac
    done

    # Validate arguments
    if [[ "$OPT_ALL" == "true" ]]; then
        DEPLOY_SERVICES=("${SERVICE_KEYS[@]}")
    fi

    if [[ ${#DEPLOY_SERVICES[@]} -eq 0 ]] && [[ "$OPT_LIST" == "false" ]] && [[ "$OPT_ROLLBACK" == "false" ]]; then
        error_exit "No services specified. Use --all or specify service names."
    fi
}

# ═══════════════════════════════════════════════════════════════════════════════
# Main Function
# ═══════════════════════════════════════════════════════════════════════════════

main() {
    # Parse arguments
    parse_arguments "$@"

    # Show header
    log "╔══════════════════════════════════════════════════════════════════╗"
    log "║              ${BOLD}OnlineShop - Docker Deploy Tool${NC}                     ║"
    log "╚══════════════════════════════════════════════════════════════════╝"

    # Handle list mode
    if [[ "$OPT_LIST" == "true" ]]; then
        list_services
        exit 0
    fi

    # Handle rollback mode
    if [[ "$OPT_ROLLBACK" == "true" ]]; then
        select_deployment_mode
        rollback_deployment
        exit 0
    fi

    # Select deployment mode if not specified
    select_deployment_mode
    if is_remote_target; then
        resolve_remote_compose_dir
    fi

    # Show configuration
    log ""
    log "${GEAR} Configuration:"
    log "   ├─ Source:      $DEPLOY_MODE"
    log "   ├─ Target:      $DEPLOY_TARGET"
    if is_remote_target; then
        log "   ├─ Server:      $DEPLOY_USER@$DEPLOY_SERVER"
    fi
    log "   ├─ Registry:    $DEPLOY_REGISTRY"
    log "   ├─ Services:    ${#DEPLOY_SERVICES[@]} service(s)"
    log "   └─ Parallel:    $([ "$OPT_PARALLEL" == "true" ] && echo "Enabled" || echo "Disabled")"

    # Pre-deployment checks
    pre_deployment_checks

    # Create backup
    create_backup
    local backup_name="$LAST_BACKUP_NAME"
    if [[ -n "$backup_name" ]]; then
        log ""
        log "   ${SAVE} Backup: $backup_name"
    fi

    # Deploy all services
    deploy_all_services
}

# ═══════════════════════════════════════════════════════════════════════════════
# Entry Point
# ═══════════════════════════════════════════════════════════════════════════════

main "$@"
