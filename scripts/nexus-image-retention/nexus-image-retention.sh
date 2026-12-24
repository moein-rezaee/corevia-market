#!/usr/bin/env bash
# ╔══════════════════════════════════════════════════════════════════════════════╗
# ║              OnlineShop - Nexus Internal Image Retention Tool               ║
# ║                                                                              ║
# ║  Keep only the latest N semantic versions for internal service images       ║
# ║  and remove older image manifests from Nexus Docker registry                ║
# ║  Usage: ./nexus-image-retention.sh [options]                                ║
# ╚══════════════════════════════════════════════════════════════════════════════╝

set -euo pipefail

if [[ -z "${BASH_VERSINFO:-}" ]] || (( BASH_VERSINFO[0] < 4 )); then
  if [[ -x "/opt/homebrew/bin/bash" ]]; then
    exec /opt/homebrew/bin/bash "$0" "$@"
  fi
  if [[ -x "/usr/local/bin/bash" ]]; then
    exec /usr/local/bin/bash "$0" "$@"
  fi
  echo "ERROR: This script requires Bash 4+ (associative arrays are used)." >&2
  echo "Current shell: ${BASH:-unknown}" >&2
  echo "Try running with a newer bash, for example:" >&2
  echo "  /opt/homebrew/bin/bash ./nexus-image-retention.sh --dry-run --all-internal -y" >&2
  exit 1
fi

SCRIPT_NAME="$(basename "$0")"

NEXUS_BASE_URL="${NEXUS_BASE_URL:-http://nexus.example.invalid:8081}"
NEXUS_REGISTRY_URL="${NEXUS_REGISTRY_URL:-http://nexus.example.invalid:8083}"
NEXUS_REPOSITORY="${NEXUS_REPOSITORY:-docker-hosted}"
KEEP_COUNT="${KEEP_COUNT:-2}"
INTERNAL_IMAGES_DEFAULT="identity-service,otp-service,notification-service,customer-service,catalog-service,basket-service,order-service,invoice-service,payment-service,gateway,sepidar-gateway"
IMAGES_CSV="${IMAGES_CSV:-$INTERNAL_IMAGES_DEFAULT}"

NEXUS_USERNAME="${NEXUS_USERNAME:-}"
NEXUS_PASSWORD="${NEXUS_PASSWORD:-}"

VERBOSE=0
DRY_RUN=0
ASSUME_YES=0
SKIP_CONFIRM=0
PROTECT_LOCAL_ACTIVE=1

IMAGES=()

declare -A PLAN_STATUS=()
declare -A PLAN_ERROR=()
declare -A PLAN_KEEP_CSV=()
declare -A PLAN_DELETE_CSV=()
declare -A PLAN_ALL_SEMVER_CSV=()
declare -A PLAN_TOTAL_BYTES=()
declare -A PLAN_KEEP_BYTES=()
declare -A PLAN_DELETE_BYTES=()

declare -A RESULT_DELETED_CSV=()
declare -A RESULT_NOT_DELETED_CSV=()
declare -A RESULT_CURRENT_CSV=()
declare -A RESULT_CURRENT_BYTES=()

declare -A TAG_SIZE_BYTES=()

RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
CYAN='\033[0;36m'
GRAY='\033[0;90m'
WHITE='\033[1;37m'
BOLD='\033[1m'
NC='\033[0m'

CHECK="✅"
CROSS="❌"
WARN="⚠️"
INFO="ℹ️"
TRASH="🗑️"

print_usage() {
  cat <<EOF
Usage: $SCRIPT_NAME [options]

Remove old tags from internal Nexus Docker images while keeping only latest versions.

Options:
  --nexus-base-url URL      Nexus UI/API base URL (default: $NEXUS_BASE_URL)
  --registry-url URL        Nexus Docker registry URL (default: $NEXUS_REGISTRY_URL)
  --repository NAME         Nexus repository name (default: $NEXUS_REPOSITORY)
  --keep N                  Number of latest semantic versions to keep (default: $KEEP_COUNT)
  --images CSV              Comma-separated image names to process
  --all-internal            Use built-in internal services image list
  --skip-confirm            Skip destructive confirmation prompt
  --no-local-protection     Do not protect tags used by running local containers
  -y, --yes                 Non-interactive mode
  -d, --dry-run             Print actions without deleting
  -v, --verbose             Verbose output
  -h, --help                Show help

Environment Variables:
  NEXUS_BASE_URL            Same as --nexus-base-url
  NEXUS_REGISTRY_URL        Same as --registry-url
  NEXUS_REPOSITORY          Same as --repository
  KEEP_COUNT                Same as --keep
  IMAGES_CSV                Same as --images
  NEXUS_USERNAME            Nexus username (required for Nexus access)
  NEXUS_PASSWORD            Nexus password (required for Nexus access)

Examples:
  ./$SCRIPT_NAME --dry-run
  ./$SCRIPT_NAME --keep 2 --images "basket-service,order-service" -y
  NEXUS_USERNAME=admin NEXUS_PASSWORD=*** ./$SCRIPT_NAME --all-internal
EOF
}

log_info() { echo -e "${BLUE}${INFO}${NC} $*"; }
log_ok() { echo -e "${GREEN}${CHECK}${NC} $*"; }
log_warn() { echo -e "${YELLOW}${WARN}${NC} $*" >&2; }
log_err() { echo -e "${RED}${CROSS}${NC} $*" >&2; }

verbose() {
  if [[ "$VERBOSE" -eq 1 ]]; then
    echo -e "${GRAY}[debug]${NC} $*"
  fi
}

require_cmd() {
  command -v "$1" >/dev/null 2>&1 || {
    log_err "Missing required command: $1"
    exit 1
  }
}

join_by() {
  local delimiter="$1"
  shift
  local first=1
  local value
  for value in "$@"; do
    if [[ $first -eq 1 ]]; then
      printf "%s" "$value"
      first=0
    else
      printf "%s%s" "$delimiter" "$value"
    fi
  done
}

split_csv() {
  local csv="$1"
  local item
  local arr=()
  IFS=',' read -r -a arr <<<"$csv"
  for item in "${arr[@]}"; do
    item="$(echo "$item" | xargs)"
    [[ -n "$item" ]] && IMAGES+=("$item")
  done
}

local_tag_is_active() {
  local image="$1" tag="$2"
  [[ "$PROTECT_LOCAL_ACTIVE" -eq 1 ]] || return 1
  command -v docker >/dev/null 2>&1 || return 1
  docker ps --format '{{.Image}}' 2>/dev/null | sed 's/@sha256:.*//' | grep -Fxq "${image}:${tag}"
}

curl_with_auth() {
  if [[ -n "$NEXUS_USERNAME" && -n "$NEXUS_PASSWORD" ]]; then
    curl -u "${NEXUS_USERNAME}:${NEXUS_PASSWORD}" "$@"
  else
    curl "$@"
  fi
}

normalize_registry_url() {
  NEXUS_REGISTRY_URL="${NEXUS_REGISTRY_URL%/}"
  NEXUS_BASE_URL="${NEXUS_BASE_URL%/}"
}

require_nexus_credentials() {
  if [[ -z "$NEXUS_USERNAME" || -z "$NEXUS_PASSWORD" ]]; then
    log_err "NEXUS_USERNAME and NEXUS_PASSWORD are required; credentials must be supplied at runtime"
    exit 1
  fi
}

validate_inputs() {
  if ! [[ "$KEEP_COUNT" =~ ^[0-9]+$ ]] || [[ "$KEEP_COUNT" -lt 1 ]]; then
    log_err "--keep must be an integer >= 1"
    exit 1
  fi

  if [[ "${#IMAGES[@]}" -eq 0 ]]; then
    log_err "No images selected. Use --images or --all-internal."
    exit 1
  fi
}

confirm_destructive() {
  if [[ "$DRY_RUN" -eq 1 || "$ASSUME_YES" -eq 1 || "$SKIP_CONFIRM" -eq 1 ]]; then
    return 0
  fi
  echo
  read -r -p "Delete old manifests in Nexus for selected images? [y/N] " answer
  [[ "$answer" == "y" || "$answer" == "Y" ]]
}

fetch_tags_json() {
  local image="$1"
  curl_with_auth -fsS "${NEXUS_REGISTRY_URL}/v2/${image}/tags/list"
}

fetch_tags_http_code() {
  local image="$1"
  local code
  code="$(curl_with_auth -sS -o /dev/null -w '%{http_code}' "${NEXUS_REGISTRY_URL}/v2/${image}/tags/list" || true)"
  echo "${code:-000}"
}

status_from_http_code() {
  local code="$1"
  case "$code" in
    200) echo "ready" ;;
    401) echo "unauthorized" ;;
    403) echo "forbidden" ;;
    404) echo "not-found" ;;
    000) echo "network-error" ;;
    *) echo "http-${code}" ;;
  esac
}

extract_semver_tags() {
  local tags_json="$1"
  echo "$tags_json" \
    | jq -r '.tags[]? // empty' \
    | awk '/^[vV]?[0-9]+\.[0-9]+\.[0-9]+([.-][0-9A-Za-z.-]+)?$/ { print }'
}

select_keep_delete() {
  local semver_tags_input="$1"
  local keep_list
  local delete_list

  if [[ -z "$semver_tags_input" ]]; then
    echo "||"
    return 0
  fi

  keep_list="$(echo "$semver_tags_input" | sort -rV | sed -n "1,${KEEP_COUNT}p" | sed '/^$/d')"
  delete_list="$(echo "$semver_tags_input" | sort -rV | tail -n +"$((KEEP_COUNT + 1))" | sed '/^$/d')"

  echo "${keep_list//$'\n'/,}|${delete_list//$'\n'/,}"
}

fetch_manifest_digest() {
  local image="$1"
  local tag="$2"
  local headers

  headers="$(curl_with_auth -fsSI \
    -H 'Accept: application/vnd.docker.distribution.manifest.v2+json' \
    "${NEXUS_REGISTRY_URL}/v2/${image}/manifests/${tag}")"

  echo "$headers" | awk 'BEGIN{IGNORECASE=1} /^Docker-Content-Digest:/ {print $2}' | tr -d '\r'
}

fetch_manifest_json() {
  local image="$1"
  local reference="$2"
  curl_with_auth -fsS \
    -H 'Accept: application/vnd.docker.distribution.manifest.v2+json, application/vnd.docker.distribution.manifest.list.v2+json, application/vnd.oci.image.manifest.v1+json, application/vnd.oci.image.index.v1+json' \
    "${NEXUS_REGISTRY_URL}/v2/${image}/manifests/${reference}"
}

delete_manifest_digest() {
  local image="$1"
  local digest="$2"

  if [[ "$DRY_RUN" -eq 1 ]]; then
    log_info "[dry-run] delete ${image}@${digest}"
    return 0
  fi

  curl_with_auth -fsS -X DELETE "${NEXUS_REGISTRY_URL}/v2/${image}/manifests/${digest}" >/dev/null
}

process_image() {
  :
}

count_csv_items() {
  local csv="$1"
  if [[ -z "$csv" ]]; then
    echo 0
    return
  fi
  awk -F',' '{ print NF }' <<<"$csv"
}

human_bytes() {
  local bytes="$1"
  if [[ -z "$bytes" || "$bytes" -lt 0 ]]; then
    bytes=0
  fi
  awk -v b="$bytes" '
    function human(x) {
      s="B KiB MiB GiB TiB PiB";
      n=split(s, u, " ");
      i=1;
      while (x>=1024 && i<n) { x/=1024; i++ }
      return sprintf("%.2f %s", x, u[i]);
    }
    BEGIN { print human(b) }'
}

csv_to_lines() {
  local csv="$1"
  if [[ -z "$csv" ]]; then
    echo "-"
    return
  fi
  echo "$csv" | tr ',' '\n'
}

append_csv_value() {
  local csv="$1"
  local value="$2"
  if [[ -z "$csv" ]]; then
    echo "$value"
  else
    echo "${csv},${value}"
  fi
}

csv_contains_value() {
  local csv="$1"
  local needle="$2"
  IFS=',' read -r -a items <<<"$csv"
  local item
  for item in "${items[@]}"; do
    [[ "$item" == "$needle" ]] && return 0
  done
  return 1
}

get_tag_logical_size_bytes() {
  local image="$1"
  local tag="$2"
  local key manifest_json media_type size
  key="${image}|${tag}"

  if [[ -n "${TAG_SIZE_BYTES[$key]-}" ]]; then
    echo "${TAG_SIZE_BYTES[$key]}"
    return
  fi

  if ! manifest_json="$(fetch_manifest_json "$image" "$tag" 2>/dev/null)"; then
    TAG_SIZE_BYTES["$key"]=0
    echo 0
    return
  fi

  media_type="$(jq -r '.mediaType // ""' <<<"$manifest_json")"
  if [[ "$media_type" == *"manifest.list"* || "$media_type" == *"image.index"* ]]; then
    size="$(jq -r '((.manifests // []) | map(.size // 0) | add) // 0' <<<"$manifest_json")"
  else
    size="$(jq -r '(.config.size // 0) + (((.layers // []) | map(.size // 0) | add) // 0)' <<<"$manifest_json")"
  fi

  if ! [[ "$size" =~ ^[0-9]+$ ]]; then
    size=0
  fi

  TAG_SIZE_BYTES["$key"]="$size"
  echo "$size"
}

sum_csv_tag_sizes_bytes() {
  local image="$1"
  local csv="$2"
  local total=0 tag size
  if [[ -z "$csv" || "$csv" == "-" ]]; then
    echo 0
    return
  fi
  IFS=',' read -r -a tags <<<"$csv"
  for tag in "${tags[@]}"; do
    [[ -n "$tag" && "$tag" != "-" ]] || continue
    size="$(get_tag_logical_size_bytes "$image" "$tag")"
    total=$((total + size))
  done
  echo "$total"
}

fetch_current_semver_csv() {
  local image="$1"
  local tags_json semver_sorted
  local code

  code="$(fetch_tags_http_code "$image")"
  if [[ "$code" != "200" ]]; then
    echo "unavailable(${code})"
    return
  fi

  if ! tags_json="$(fetch_tags_json "$image" 2>/dev/null)"; then
    echo "unavailable(fetch-failed)"
    return
  fi

  semver_sorted="$(extract_semver_tags "$tags_json" | sort -rV | sed '/^$/d')"
  if [[ -z "$semver_sorted" ]]; then
    echo "-"
    return
  fi

  echo "${semver_sorted//$'\n'/,}"
}

fetch_current_semver_bytes() {
  local image="$1"
  local current_csv
  current_csv="$(fetch_current_semver_csv "$image")"
  if [[ "$current_csv" == unavailable* ]]; then
    echo 0
    return
  fi
  sum_csv_tag_sizes_bytes "$image" "$current_csv"
}

build_plan_for_image() {
  local image="$1"
  local tags_json semver_tags split keep_csv delete_csv code

  PLAN_STATUS["$image"]="ready"
  PLAN_ERROR["$image"]=""
  PLAN_KEEP_CSV["$image"]=""
  PLAN_DELETE_CSV["$image"]=""

  code="$(fetch_tags_http_code "$image")"
  PLAN_STATUS["$image"]="$(status_from_http_code "$code")"

  if [[ "$code" != "200" ]]; then
    case "$code" in
      401)
        PLAN_ERROR["$image"]="Unauthorized (401). Set NEXUS_USERNAME/NEXUS_PASSWORD."
        ;;
      403)
        PLAN_ERROR["$image"]="Forbidden (403). Account lacks read permission."
        ;;
      404)
        PLAN_ERROR["$image"]="Image/repository not found (404)."
        ;;
      000)
        PLAN_ERROR["$image"]="Network/connection error (000). Check NEXUS_REGISTRY_URL."
        ;;
      *)
        PLAN_ERROR["$image"]="HTTP error (${code}) while reading tags."
        ;;
    esac
    return
  fi

  if ! tags_json="$(fetch_tags_json "$image" 2>/dev/null)"; then
    PLAN_STATUS["$image"]="fetch-failed"
    PLAN_ERROR["$image"]="Tag list fetch failed after HTTP 200."
    return
  fi

  semver_tags="$(extract_semver_tags "$tags_json")"
  if [[ -z "$semver_tags" ]]; then
    PLAN_STATUS["$image"]="no-semver"
    PLAN_ERROR["$image"]="No semantic-version tags found"
    return
  fi

  split="$(select_keep_delete "$semver_tags")"
  keep_csv="${split%%|*}"
  delete_csv="${split#*|}"
  PLAN_ALL_SEMVER_CSV["$image"]="${semver_tags//$'\n'/,}"

  PLAN_KEEP_CSV["$image"]="$keep_csv"
  PLAN_DELETE_CSV["$image"]="$delete_csv"
  PLAN_TOTAL_BYTES["$image"]="$(sum_csv_tag_sizes_bytes "$image" "${PLAN_ALL_SEMVER_CSV[$image]}")"
  PLAN_KEEP_BYTES["$image"]="$(sum_csv_tag_sizes_bytes "$image" "$keep_csv")"
  PLAN_DELETE_BYTES["$image"]="$(sum_csv_tag_sizes_bytes "$image" "$delete_csv")"
}

build_deletion_plan() {
  local image
  for image in "${IMAGES[@]}"; do
    build_plan_for_image "$image"
  done
}

print_pre_delete_report() {
  local image
  local keep_csv delete_csv keep_count delete_count total_delete
  local total_all_bytes total_keep_bytes total_delete_bytes
  local image_total_bytes image_keep_bytes image_delete_bytes
  total_delete=0
  total_all_bytes=0
  total_keep_bytes=0
  total_delete_bytes=0

  echo
  echo -e "${INFO} ${BOLD}Pre-deletion plan:${NC}"

  for image in "${IMAGES[@]}"; do
    keep_csv="${PLAN_KEEP_CSV[$image]}"
    delete_csv="${PLAN_DELETE_CSV[$image]}"
    keep_count="$(count_csv_items "$keep_csv")"
    delete_count="$(count_csv_items "$delete_csv")"
    total_delete=$((total_delete + delete_count))
    image_total_bytes="${PLAN_TOTAL_BYTES[$image]-0}"
    image_keep_bytes="${PLAN_KEEP_BYTES[$image]-0}"
    image_delete_bytes="${PLAN_DELETE_BYTES[$image]-0}"
    total_all_bytes=$((total_all_bytes + image_total_bytes))
    total_keep_bytes=$((total_keep_bytes + image_keep_bytes))
    total_delete_bytes=$((total_delete_bytes + image_delete_bytes))

    echo
    echo -e "  ${BOLD}${image}${NC}"
    echo -e "    Status: ${PLAN_STATUS[$image]}"
    if [[ -n "${PLAN_ERROR[$image]}" ]]; then
      echo -e "    Note: ${PLAN_ERROR[$image]}"
    fi
    echo -e "    Keep (${keep_count}):"
    csv_to_lines "$keep_csv" | sed 's/^/      - /'
    echo -e "    Delete (${delete_count}):"
    csv_to_lines "$delete_csv" | sed 's/^/      - /'
    echo -e "    Size now: $(human_bytes "$image_total_bytes")"
    echo -e "    Planned keep size: $(human_bytes "$image_keep_bytes")"
    echo -e "    Planned free size: $(human_bytes "$image_delete_bytes")"
  done

  echo
  echo -e "${INFO} Total delete candidates: ${BOLD}${total_delete}${NC}"
  echo -e "${INFO} Total size now: ${BOLD}$(human_bytes "$total_all_bytes")${NC}"
  echo -e "${INFO} Total planned keep size: ${BOLD}$(human_bytes "$total_keep_bytes")${NC}"
  echo -e "${INFO} Total planned free size: ${BOLD}$(human_bytes "$total_delete_bytes")${NC}"
}

execute_plan_for_image() {
  local image="$1"
  local delete_csv tag digest
  local deleted_csv not_deleted_csv

  deleted_csv=""
  not_deleted_csv=""
  delete_csv="${PLAN_DELETE_CSV[$image]}"

  echo
  log_info "Executing image: ${WHITE}${image}${NC}"

  if [[ "${PLAN_STATUS[$image]}" != "ready" ]]; then
    log_warn "Skipped (${PLAN_STATUS[$image]}): ${PLAN_ERROR[$image]}"
    RESULT_NOT_DELETED_CSV["$image"]="all-tags-skipped [${PLAN_STATUS[$image]}]"
    RESULT_CURRENT_CSV["$image"]="$(fetch_current_semver_csv "$image")"
    RESULT_CURRENT_BYTES["$image"]="$(fetch_current_semver_bytes "$image")"
    return
  fi

  if [[ -z "$delete_csv" ]]; then
    log_ok "No old semantic tags to delete."
    RESULT_CURRENT_CSV["$image"]="$(fetch_current_semver_csv "$image")"
    RESULT_CURRENT_BYTES["$image"]="$(fetch_current_semver_bytes "$image")"
    return
  fi

  IFS=',' read -r -a delete_tags <<<"$delete_csv"
  for tag in "${delete_tags[@]}"; do
    [[ -n "$tag" ]] || continue

    if local_tag_is_active "$image" "$tag"; then
      not_deleted_csv="$(append_csv_value "$not_deleted_csv" "${tag} [local-active]")"
      log_warn "Skipped ${image}:${tag}; it is used by a running local container."
      continue
    fi

    if [[ "$DRY_RUN" -eq 1 ]]; then
      not_deleted_csv="$(append_csv_value "$not_deleted_csv" "${tag} [dry-run]")"
      log_info "[dry-run] planned delete: ${image}:${tag}"
      continue
    fi

    digest="$(fetch_manifest_digest "$image" "$tag" || true)"
    if [[ -z "$digest" ]]; then
      not_deleted_csv="$(append_csv_value "$not_deleted_csv" "${tag} [digest-not-found]")"
      log_warn "Digest not found for ${image}:${tag}"
      continue
    fi

    if delete_manifest_digest "$image" "$digest"; then
      deleted_csv="$(append_csv_value "$deleted_csv" "$tag")"
      log_ok "${TRASH} Deleted ${image}:${tag} (${digest})"
    else
      not_deleted_csv="$(append_csv_value "$not_deleted_csv" "${tag} [delete-failed]")"
      log_warn "Delete failed for ${image}:${tag}"
    fi
  done

  RESULT_DELETED_CSV["$image"]="$deleted_csv"
  RESULT_NOT_DELETED_CSV["$image"]="$not_deleted_csv"
  RESULT_CURRENT_CSV["$image"]="$(fetch_current_semver_csv "$image")"
  RESULT_CURRENT_BYTES["$image"]="$(fetch_current_semver_bytes "$image")"
}

execute_deletion_plan() {
  local image
  for image in "${IMAGES[@]}"; do
    execute_plan_for_image "$image"
  done
}

print_post_delete_report() {
  local image
  local deleted_csv not_deleted_csv current_csv
  local deleted_count not_deleted_count
  local before_bytes current_bytes freed_bytes
  local total_before_bytes total_current_bytes total_freed_bytes
  total_before_bytes=0
  total_current_bytes=0
  total_freed_bytes=0

  echo
  echo -e "${INFO} ${BOLD}Post-execution report:${NC}"

  for image in "${IMAGES[@]}"; do
    deleted_csv="${RESULT_DELETED_CSV[$image]-}"
    not_deleted_csv="${RESULT_NOT_DELETED_CSV[$image]-}"
    current_csv="${RESULT_CURRENT_CSV[$image]-}"
    current_bytes="${RESULT_CURRENT_BYTES[$image]-0}"
    before_bytes="${PLAN_TOTAL_BYTES[$image]-0}"
    if (( before_bytes > current_bytes )); then
      freed_bytes=$((before_bytes - current_bytes))
    else
      freed_bytes=0
    fi
    total_before_bytes=$((total_before_bytes + before_bytes))
    total_current_bytes=$((total_current_bytes + current_bytes))
    total_freed_bytes=$((total_freed_bytes + freed_bytes))

    deleted_count="$(count_csv_items "$deleted_csv")"
    not_deleted_count="$(count_csv_items "$not_deleted_csv")"

    echo
    echo -e "  ${BOLD}${image}${NC}"
    echo -e "    Deleted (${deleted_count}):"
    csv_to_lines "$deleted_csv" | sed 's/^/      - /'
    echo -e "    Not deleted (${not_deleted_count}):"
    csv_to_lines "$not_deleted_csv" | sed 's/^/      - /'
    echo -e "    Existing semantic tags now:"
    csv_to_lines "$current_csv" | sed 's/^/      - /'
    echo -e "    Size before: $(human_bytes "$before_bytes")"
    echo -e "    Size now: $(human_bytes "$current_bytes")"
    echo -e "    Freed size: $(human_bytes "$freed_bytes")"
  done

  echo
  echo -e "${INFO} Total size before: ${BOLD}$(human_bytes "$total_before_bytes")${NC}"
  echo -e "${INFO} Total size now: ${BOLD}$(human_bytes "$total_current_bytes")${NC}"
  echo -e "${INFO} Total freed size: ${BOLD}$(human_bytes "$total_freed_bytes")${NC}"
}

print_header() {
  echo
  echo -e "${CYAN}╔══════════════════════════════════════════════════════════════════════════════╗${NC}"
  echo -e "${CYAN}║${NC}${BOLD}${WHITE}            OnlineShop - Nexus Internal Image Retention Tool                 ${NC}${CYAN}║${NC}"
  echo -e "${CYAN}╚══════════════════════════════════════════════════════════════════════════════╝${NC}"
  echo
}

print_config() {
  echo -e "${INFO} ${BOLD}Configuration:${NC}"
  echo -e "   ${GRAY}├─${NC} Nexus base URL:   ${YELLOW}${NEXUS_BASE_URL}${NC}"
  echo -e "   ${GRAY}├─${NC} Registry URL:     ${YELLOW}${NEXUS_REGISTRY_URL}${NC}"
  echo -e "   ${GRAY}├─${NC} Repository:       ${YELLOW}${NEXUS_REPOSITORY}${NC}"
  echo -e "   ${GRAY}├─${NC} Keep versions:    ${YELLOW}${KEEP_COUNT}${NC}"
  echo -e "   ${GRAY}├─${NC} Dry-run:          ${YELLOW}$([[ "$DRY_RUN" -eq 1 ]] && echo yes || echo no)${NC}"
  echo -e "   ${GRAY}└─${NC} Images:           ${YELLOW}$(join_by ', ' "${IMAGES[@]}")${NC}"
  echo
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --nexus-base-url)
      NEXUS_BASE_URL="$2"
      shift 2
      ;;
    --registry-url)
      NEXUS_REGISTRY_URL="$2"
      shift 2
      ;;
    --repository)
      NEXUS_REPOSITORY="$2"
      shift 2
      ;;
    --keep)
      KEEP_COUNT="$2"
      shift 2
      ;;
    --images)
      IMAGES_CSV="$2"
      shift 2
      ;;
    --all-internal)
      IMAGES_CSV="$INTERNAL_IMAGES_DEFAULT"
      shift
      ;;
    --skip-confirm)
      SKIP_CONFIRM=1
      shift
      ;;
    --no-local-protection)
      PROTECT_LOCAL_ACTIVE=0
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
      log_err "Unknown option: $1"
      echo
      print_usage
      exit 1
      ;;
  esac
done

require_cmd curl
require_cmd jq
require_cmd awk
require_cmd sort
require_cmd sed

normalize_registry_url
require_nexus_credentials
split_csv "$IMAGES_CSV"
validate_inputs

print_header
print_config

build_deletion_plan
print_pre_delete_report

if ! confirm_destructive; then
  log_warn "Cancelled by user."
  exit 0
fi

execute_deletion_plan
print_post_delete_report

echo
log_ok "Retention execution completed."
