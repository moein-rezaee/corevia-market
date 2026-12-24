#!/bin/bash
#
# nexus-mirror.sh
#
# Mirrors third-party infrastructure images into a Nexus Docker hosted registry
# by pulling, tagging, and pushing.
#
# Default target platform is linux/amd64 to match typical Linux servers.
#
set -euo pipefail

SCRIPT_NAME="$(basename "$0")"

REGISTRY="${REGISTRY:-nexus.example.invalid:8083}"
PLATFORM="${PLATFORM:-linux/amd64}"

VERBOSE=0
DRY_RUN=0
ASSUME_YES=0
DO_LOGIN=1
MIRROR_ALL=0
SELECTED_SERVICES=()

RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m'

CHECK="✅"
CROSS="❌"
WARN="⚠️"
INFO="ℹ️"

print_usage() {
  cat <<EOF
Usage: $SCRIPT_NAME [options] [service...]

Mirrors infra images into Nexus by: docker pull -> docker tag -> docker push

Options:
  -r, --registry REG       Target registry (default: $REGISTRY)
  --platform PLATFORM      Pull platform (default: $PLATFORM)
  -l, --list               List supported services
  -a, --all                Mirror all supported services
  --services CSV           Comma-separated service list (alternative to positional args)
  -n, --no-login           Skip 'docker login'
  -y, --yes                Non-interactive mode
  -d, --dry-run            Print commands without executing
  -v, --verbose            Verbose output
  -h, --help               Show help

Environment Variables:
  REGISTRY                 Same as --registry
  PLATFORM                 Same as --platform
  DOCKER_USERNAME          Used for docker login (optional)
  DOCKER_PASSWORD          Used for docker login (optional)

Examples:
  ./$SCRIPT_NAME --list
  ./$SCRIPT_NAME --all
  ./$SCRIPT_NAME nginx minio pgadmin
  ./$SCRIPT_NAME --services nginx,minio,postgres
  REGISTRY=nexus.example.invalid:8083 PLATFORM=linux/amd64 ./$SCRIPT_NAME
  ./$SCRIPT_NAME --registry nexus.example.invalid:8083 --platform linux/amd64
EOF
}

log_info() { echo -e "${INFO} $*"; }
log_warn() { echo -e "${YELLOW}${WARN} $*${NC}" >&2; }
log_ok() { echo -e "${GREEN}${CHECK} $*${NC}"; }
log_err() { echo -e "${RED}${CROSS} $*${NC}" >&2; }

run_cmd() {
  if [[ "$DRY_RUN" -eq 1 ]]; then
    echo "[dry-run] $*"
    return 0
  fi
  if [[ "$VERBOSE" -eq 1 ]]; then
    echo "+ $*"
  fi
  "$@"
}

require_cmd() {
  command -v "$1" >/dev/null 2>&1 || {
    log_err "Missing required command: $1"
    exit 1
  }
}

confirm() {
  local prompt="$1"
  if [[ "$ASSUME_YES" -eq 1 ]]; then
    return 0
  fi
  read -r -p "$prompt [y/N] " answer
  [[ "$answer" == "y" || "$answer" == "Y" ]]
}

list_services() {
  cat <<EOF
Supported services:
  - nginx       (nginx:1.27.3)
  - minio       (minio/minio:RELEASE.2024-12-18T13-15-44Z)
  - pgadmin     (dpage/pgadmin4:latest)
  - postgres    (postgres:16-alpine)
  - redis       (redis:alpine)
  - rabbitmq    (rabbitmq:3-management-alpine)
  - sqlserver   (mcr.microsoft.com/mssql/server:2022-latest)
  - portainer   (portainer/portainer-ce:latest)
  - nexus       (sonatype/nexus3:latest)
EOF
}

resolve_images() {
  local service="$1"
  local src=""
  local dst_repo=""
  local dst_tag=""

  case "$service" in
    nginx)
      src="nginx:1.27.3"
      dst_repo="nginx"
      dst_tag="1.27.3"
      ;;
    minio)
      src="minio/minio:RELEASE.2024-12-18T13-15-44Z"
      dst_repo="minio"
      dst_tag="RELEASE.2024-12-18T13-15-44Z"
      ;;
    pgadmin)
      src="dpage/pgadmin4:latest"
      dst_repo="pgadmin4"
      dst_tag="latest"
      ;;
    postgres)
      src="postgres:16-alpine"
      dst_repo="postgres"
      dst_tag="16-alpine"
      ;;
    redis)
      src="redis:alpine"
      dst_repo="redis"
      dst_tag="alpine"
      ;;
    rabbitmq)
      src="rabbitmq:3-management-alpine"
      dst_repo="rabbitmq"
      dst_tag="3-management-alpine"
      ;;
    sqlserver)
      src="mcr.microsoft.com/mssql/server:2022-latest"
      dst_repo="mssql-server"
      dst_tag="2022-latest"
      ;;
    portainer)
      src="portainer/portainer-ce:latest"
      dst_repo="portainer-ce"
      dst_tag="latest"
      ;;
    nexus)
      src="sonatype/nexus3:latest"
      dst_repo="nexus3"
      dst_tag="latest"
      ;;
    *)
      return 1
      ;;
  esac

  echo "$src|${REGISTRY}/${dst_repo}:${dst_tag}"
}

split_csv() {
  local csv="$1"
  local item=""

  # shellcheck disable=SC2206
  IFS=',' read -r -a items <<<"$csv"
  for item in "${items[@]}"; do
    item="$(echo "$item" | xargs)"
    if [[ -n "$item" ]]; then
      SELECTED_SERVICES+=("$item")
    fi
  done
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    -r|--registry)
      REGISTRY="$2"
      shift 2
      ;;
    --platform)
      PLATFORM="$2"
      shift 2
      ;;
    -l|--list)
      list_services
      exit 0
      ;;
    -a|--all)
      MIRROR_ALL=1
      shift
      ;;
    --services)
      split_csv "$2"
      shift 2
      ;;
    -n|--no-login)
      DO_LOGIN=0
      shift
      ;;
    -y|--yes)
      ASSUME_YES=1
      shift
      ;;
    -d|--dry-run)
      DRY_RUN=1
      shift
      ;;
    -v|--verbose)
      VERBOSE=1
      shift
      ;;
    -h|--help)
      print_usage
      exit 0
      ;;
    *)
      SELECTED_SERVICES+=("$1")
      shift
      ;;
  esac
done

require_cmd docker

if ! docker info >/dev/null 2>&1; then
  log_err "Docker daemon is not reachable. Start Docker Desktop / Docker Engine and retry."
  exit 1
fi

if [[ "$MIRROR_ALL" -eq 0 && "${#SELECTED_SERVICES[@]}" -eq 0 ]]; then
  MIRROR_ALL=1
fi

if [[ "$MIRROR_ALL" -eq 1 && "${#SELECTED_SERVICES[@]}" -gt 0 ]]; then
  log_err "Use either --all or an explicit service list (positional args / --services), not both."
  exit 1
fi

if [[ "$MIRROR_ALL" -eq 1 ]]; then
  SELECTED_SERVICES=(nginx minio pgadmin postgres redis rabbitmq sqlserver portainer nexus)
fi

if [[ "${#SELECTED_SERVICES[@]}" -eq 0 ]]; then
  log_err "No services selected."
  echo
  print_usage
  echo
  list_services
  exit 1
fi

log_info "Configuration:"
log_info "  Registry:  $REGISTRY"
log_info "  Platform:  $PLATFORM"
log_info "  Login:     $([[ "$DO_LOGIN" -eq 1 ]] && echo "yes" || echo "no")"
log_info "  Dry-run:   $([[ "$DRY_RUN" -eq 1 ]] && echo "yes" || echo "no")"
log_info "  Services:  ${SELECTED_SERVICES[*]}"

if [[ "$DO_LOGIN" -eq 1 ]]; then
  if [[ -n "${DOCKER_USERNAME:-}" && -n "${DOCKER_PASSWORD:-}" ]]; then
    log_info "Logging in to ${REGISTRY} using DOCKER_USERNAME/DOCKER_PASSWORD..."
    run_cmd bash -lc "echo \"${DOCKER_PASSWORD}\" | docker login \"${REGISTRY}\" --username \"${DOCKER_USERNAME}\" --password-stdin"
  else
    log_warn "No DOCKER_USERNAME/DOCKER_PASSWORD provided; 'docker login' may prompt interactively."
    run_cmd docker login "$REGISTRY"
  fi
fi

if ! confirm "Mirror ${#SELECTED_SERVICES[@]} image(s) into ${REGISTRY}?"; then
  log_warn "Cancelled."
  exit 0
fi

for service in "${SELECTED_SERVICES[@]}"; do
  resolved="$(resolve_images "$service" || true)"
  if [[ -z "$resolved" ]]; then
    log_err "Unknown service: $service"
    echo
    list_services
    exit 1
  fi

  src="${resolved%%|*}"
  dst="${resolved#*|}"

  echo
  log_info "Mirroring ($service): $src -> $dst"
  run_cmd docker pull --platform "$PLATFORM" "$src"
  run_cmd docker tag "$src" "$dst"
  # Always push a single-platform manifest to avoid Nexus/tag issues with
  # multi-platform indexes and attestations.
  run_cmd docker push --platform "$PLATFORM" "$dst"
  log_ok "Pushed: $dst"
done

echo
log_ok "Done. Update your docker-compose files to pull from ${REGISTRY}."
