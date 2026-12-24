#!/usr/bin/env bash
# ============================================================================
# OnlineShop Remote Cleaner Runner
# Run cleaner.sh on remote server from local machine
# ============================================================================

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
LOCAL_CLEANER_DIR="${SCRIPT_DIR}"

DEFAULT_SERVER="${DEPLOY_SERVER:-198.51.100.155}"
DEFAULT_USER="${DEPLOY_USER:-ubuntu}"
DEFAULT_KEY="${DEPLOY_SSH_KEY:-$HOME/.ssh/ar-online-shop-privatekey.pem}"
DEFAULT_REMOTE_DIR="${REMOTE_CLEANER_DIR:-/home/ubuntu/workspace/services/scripts/cleaner}"

SERVER="${DEFAULT_SERVER}"
USER_NAME="${DEFAULT_USER}"
SSH_KEY="${DEFAULT_KEY}"
REMOTE_DIR="${DEFAULT_REMOTE_DIR}"
SYNC_FILES=true
VERBOSE=false

RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
BOLD='\033[1m'
NC='\033[0m'

log_info() {
  echo -e "${BLUE}[INFO]${NC} $*"
}

log_ok() {
  echo -e "${GREEN}[OK]${NC} $*"
}

log_warn() {
  echo -e "${YELLOW}[WARN]${NC} $*"
}

log_error() {
  echo -e "${RED}[ERROR]${NC} $*" >&2
}

usage() {
  cat <<EOF
OnlineShop Remote Cleaner Runner

Usage:
  $0 [remote-options] <cleaner-command> [cleaner-options...]

Remote options:
  -s, --server <host>         SSH host (default: ${DEFAULT_SERVER})
  -u, --user <name>           SSH user (default: ${DEFAULT_USER})
  -k, --key <path>            SSH private key path (optional)
  -r, --remote-dir <path>     Remote cleaner directory (default: ${DEFAULT_REMOTE_DIR})
  --no-sync                   Do not upload cleaner files before execution
  -v, --verbose               Verbose SSH/SCP output
  -h, --help                  Show this help

Cleaner commands:
  once | monitor | start | stop | status | daemon | help

Examples:
  $0 status
  $0 start --interval 900 --max-disk-percent 88
  $0 once --prune-volumes
  $0 -s onlineshop-prod status --tail 50
  $0 --no-sync stop
EOF
}

require_cmds() {
  local cmd
  for cmd in ssh scp; do
    if ! command -v "${cmd}" >/dev/null 2>&1; then
      log_error "Required command not found: ${cmd}"
      exit 1
    fi
  done
}

build_ssh_opts() {
  SSH_OPTS=(-o StrictHostKeyChecking=accept-new -o ConnectTimeout=10)
  if [[ -n "${SSH_KEY}" ]]; then
    local expanded="${SSH_KEY/#\~/$HOME}"
    if [[ -f "${expanded}" ]]; then
      SSH_OPTS+=(-i "${expanded}")
    else
      log_warn "SSH key not found at '${expanded}', continuing without explicit key."
    fi
  fi
  if [[ "${VERBOSE}" == "true" ]]; then
    SSH_OPTS+=(-v)
  fi
}

remote_target() {
  printf "%s@%s" "${USER_NAME}" "${SERVER}"
}

sync_cleaner_files() {
  local target tmp_dir
  target="$(remote_target)"
  tmp_dir="/tmp/onlineshop-cleaner-sync.$$"

  log_info "Syncing cleaner files to remote host (${target}) ..."
  ssh "${SSH_OPTS[@]}" "${target}" "mkdir -p '${tmp_dir}' '${REMOTE_DIR}'"
  scp "${SSH_OPTS[@]}" \
    "${LOCAL_CLEANER_DIR}/cleaner.sh" \
    "${LOCAL_CLEANER_DIR}/README.md" \
    "${LOCAL_CLEANER_DIR}/README.fa.md" \
    "${target}:${tmp_dir}/"
  ssh "${SSH_OPTS[@]}" "${target}" \
    "cp -f '${tmp_dir}/cleaner.sh' '${tmp_dir}/README.md' '${tmp_dir}/README.fa.md' '${REMOTE_DIR}/' && chmod +x '${REMOTE_DIR}/cleaner.sh' && rm -rf '${tmp_dir}'"
  log_ok "Remote cleaner files updated."
}

quote_args() {
  local out=""
  local item
  for item in "$@"; do
    out+=" $(printf "%q" "${item}")"
  done
  printf "%s" "${out}"
}

run_remote_cleaner() {
  local target cmd
  target="$(remote_target)"
  cmd="cd $(printf "%q" "${REMOTE_DIR}") && ./cleaner.sh $(printf "%q" "${CLEANER_COMMAND}")$(quote_args "${CLEANER_ARGS[@]}")"

  log_info "Running on ${target}:${REMOTE_DIR}"
  if [[ "${VERBOSE}" == "true" ]]; then
    log_info "Remote command: ${cmd}"
  fi
  ssh "${SSH_OPTS[@]}" "${target}" "${cmd}"
}

require_cmds

REMOTE_ARGS=()
while [[ $# -gt 0 ]]; do
  case "$1" in
    -s|--server)
      SERVER="$2"
      shift 2
      ;;
    -u|--user)
      USER_NAME="$2"
      shift 2
      ;;
    -k|--key)
      SSH_KEY="$2"
      shift 2
      ;;
    -r|--remote-dir)
      REMOTE_DIR="$2"
      shift 2
      ;;
    --no-sync)
      SYNC_FILES=false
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
    *)
      REMOTE_ARGS+=("$1")
      shift
      ;;
  esac
done

if [[ ${#REMOTE_ARGS[@]} -eq 0 ]]; then
  usage
  exit 1
fi

CLEANER_COMMAND="${REMOTE_ARGS[0]}"
CLEANER_ARGS=("${REMOTE_ARGS[@]:1}")

case "${CLEANER_COMMAND}" in
  once|monitor|start|stop|status|daemon|help)
    ;;
  *)
    log_error "Invalid cleaner command: ${CLEANER_COMMAND}"
    usage
    exit 1
    ;;
esac

build_ssh_opts

if [[ "${SYNC_FILES}" == "true" ]]; then
  sync_cleaner_files
fi

run_remote_cleaner

