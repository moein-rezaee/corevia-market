#!/usr/bin/env bash
# ============================================================================
# OnlineShop Server Cleaner & Monitor
# Safe Docker cleanup + periodic health/resource checks
# ============================================================================

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
LOG_DIR="${SCRIPT_DIR}/logs"
DEFAULT_LOG_FILE="${LOG_DIR}/cleaner.log"
DEFAULT_PID_FILE="${LOG_DIR}/cleaner.pid"
DEFAULT_WORKSPACE_DIR="$(cd "${SCRIPT_DIR}/../.." && pwd)"

INTERVAL_SECONDS=1800
IMAGE_RETAIN_HOURS=168
BUILD_CACHE_RETAIN_HOURS=72
CONTAINER_RETAIN_HOURS=24
NETWORK_RETAIN_HOURS=168
MAX_DISK_PERCENT=90
MAX_MEM_PERCENT=90
MAX_SWAP_PERCENT=80
WORKSPACE_DIR="${CLEANER_WORKSPACE_DIR:-${DEFAULT_WORKSPACE_DIR}}"
HOST_TMP_RETAIN_HOURS=24
BUILDER_PRUNE_ALL=false
PRUNE_VOLUMES=false
AGGRESSIVE=false
CLEAN_WORKSPACE_TMP=false
TRUNCATE_NGINX_LOGS=false
APT_CLEAN=false
JOURNAL_VACUUM_SIZE=""
DRY_RUN=false
QUIET=false
TAIL_LINES=20

LOG_FILE="${DEFAULT_LOG_FILE}"
PID_FILE="${DEFAULT_PID_FILE}"
DOCKER_CMD=(docker)

RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
CYAN='\033[0;36m'
GRAY='\033[0;90m'
BOLD='\033[1m'
NC='\033[0m'

print_header() {
  [[ "${QUIET}" == "true" ]] && return 0
  echo ""
  echo -e "${CYAN}╔══════════════════════════════════════════════════════════════════════════════╗${NC}"
  echo -e "${CYAN}║${NC}${BOLD}                   OnlineShop - Cleaner & Monitor                            ${NC}${CYAN}║${NC}"
  echo -e "${CYAN}╚══════════════════════════════════════════════════════════════════════════════╝${NC}"
  echo ""
}

timestamp() {
  date '+%Y-%m-%d %H:%M:%S'
}

log_plain() {
  local level="$1"
  shift
  mkdir -p "${LOG_DIR}"
  printf '[%s] [%s] %s\n' "$(timestamp)" "${level}" "$*" >> "${LOG_FILE}"
}

log_info() {
  log_plain "INFO" "$*"
  [[ "${QUIET}" == "true" ]] || echo -e "${BLUE}[INFO]${NC} $*"
}

log_ok() {
  log_plain "OK" "$*"
  [[ "${QUIET}" == "true" ]] || echo -e "${GREEN}[OK]${NC} $*"
}

log_warn() {
  log_plain "WARN" "$*"
  [[ "${QUIET}" == "true" ]] || echo -e "${YELLOW}[WARN]${NC} $*"
}

log_error() {
  log_plain "ERROR" "$*"
  echo -e "${RED}[ERROR]${NC} $*" >&2
}

run_cmd() {
  if [[ "${DRY_RUN}" == "true" ]]; then
    log_info "DRY-RUN: $*"
    return 0
  fi
  "$@"
}

human_size() {
  local path="$1"
  if [[ -e "${path}" ]]; then
    du -sh -- "${path}" 2>/dev/null | awk '{print $1}'
  else
    echo "0B"
  fi
}

remove_path() {
  local path="$1"
  [[ -e "${path}" ]] || return 0
  log_info "Removing host artifact: ${path} ($(human_size "${path}"))"
  if [[ "${DRY_RUN}" == "true" ]]; then
    return 0
  fi
  rm -rf -- "${path}"
}

cleanup_workspace_tmp() {
  local tmp_dir="${WORKSPACE_DIR}/tmp"
  local retain_minutes=$((HOST_TMP_RETAIN_HOURS * 60))

  if [[ ! -d "${tmp_dir}" ]]; then
    log_warn "Workspace tmp directory not found: ${tmp_dir}"
    return 0
  fi

  log_info "Cleaning workspace tmp build artifacts older than ${HOST_TMP_RETAIN_HOURS}h in ${tmp_dir}"
  while IFS= read -r -d '' path; do
    remove_path "${path}"
  done < <(
    find "${tmp_dir}" -mindepth 1 -maxdepth 1 \
      \( -name '*build*' -o -name '*.patch' -o -name '*.tmp' -o -name '*-partial' \) \
      -mmin +"${retain_minutes}" -print0
  )
}

truncate_log_file() {
  local file="$1"
  [[ -f "${file}" ]] || return 0
  log_info "Truncating log file: ${file} ($(human_size "${file}"))"
  if [[ "${DRY_RUN}" == "true" ]]; then
    return 0
  fi

  if command -v truncate >/dev/null 2>&1 && truncate -s 0 "${file}" 2>/dev/null; then
    return 0
  fi

  if command -v sudo >/dev/null 2>&1 && sudo -n true >/dev/null 2>&1 && command -v truncate >/dev/null 2>&1; then
    sudo truncate -s 0 "${file}"
    return 0
  fi

  log_warn "Could not truncate log file: ${file}"
}

cleanup_nginx_logs() {
  local logs_dir="${WORKSPACE_DIR}/infrastructure/nginx/logs"
  if [[ ! -d "${logs_dir}" ]]; then
    log_warn "Nginx logs directory not found: ${logs_dir}"
    return 0
  fi

  truncate_log_file "${logs_dir}/access.log"
  truncate_log_file "${logs_dir}/error.log"
}

cleanup_apt_cache() {
  if ! command -v apt-get >/dev/null 2>&1; then
    log_warn "apt-get not found; skipping apt cache cleanup."
    return 0
  fi

  log_info "Cleaning apt package cache."
  if [[ "${DRY_RUN}" == "true" ]]; then
    return 0
  fi

  if [[ "${EUID}" -eq 0 ]]; then
    apt-get clean
  elif command -v sudo >/dev/null 2>&1 && sudo -n true >/dev/null 2>&1; then
    sudo apt-get clean
  else
    log_warn "apt cache cleanup requires root or passwordless sudo; skipping apt cache cleanup."
  fi
}

cleanup_journal() {
  [[ -n "${JOURNAL_VACUUM_SIZE}" ]] || return 0
  if ! command -v journalctl >/dev/null 2>&1; then
    log_warn "journalctl not found; skipping journal cleanup."
    return 0
  fi

  log_info "Vacuuming system journal to ${JOURNAL_VACUUM_SIZE}."
  if [[ "${DRY_RUN}" == "true" ]]; then
    return 0
  fi

  if [[ "${EUID}" -eq 0 ]]; then
    journalctl --vacuum-size="${JOURNAL_VACUUM_SIZE}" >/dev/null
  elif command -v sudo >/dev/null 2>&1 && sudo -n true >/dev/null 2>&1; then
    sudo journalctl --vacuum-size="${JOURNAL_VACUUM_SIZE}" >/dev/null
  else
    log_warn "Journal cleanup requires root or passwordless sudo; skipping journal cleanup."
  fi
}

cleanup_host_files() {
  if [[ "${CLEAN_WORKSPACE_TMP}" == "true" ]]; then
    cleanup_workspace_tmp
  fi
  if [[ "${TRUNCATE_NGINX_LOGS}" == "true" ]]; then
    cleanup_nginx_logs
  fi
  if [[ "${APT_CLEAN}" == "true" ]]; then
    cleanup_apt_cache
  fi
  cleanup_journal
}

require_cmds() {
  local missing=0
  local cmd
  for cmd in docker awk sed grep df find du rm; do
    if ! command -v "${cmd}" >/dev/null 2>&1; then
      log_error "Required command not found: ${cmd}"
      missing=1
    fi
  done
  if [[ "${missing}" -ne 0 ]]; then
    exit 1
  fi
}

resolve_docker_command() {
  if docker info >/dev/null 2>&1; then
    DOCKER_CMD=(docker)
    return 0
  fi

  if command -v sudo >/dev/null 2>&1 && sudo -n docker info >/dev/null 2>&1; then
    DOCKER_CMD=(sudo -n docker)
    return 0
  fi

  return 1
}

require_docker() {
  if ! resolve_docker_command; then
    log_error "Docker daemon is not reachable with the current user or passwordless sudo."
    exit 1
  fi
}

ensure_runtime_dirs() {
  if mkdir -p "${LOG_DIR}" 2>/dev/null; then
    return 0
  fi

  # A completely full root filesystem may prevent even a small log directory
  # from being created. Keep the cleanup path usable without writing a file.
  LOG_DIR="/dev"
  LOG_FILE="/dev/null"
  PID_FILE="/dev/null"
}

is_running() {
  if [[ ! -f "${PID_FILE}" ]]; then
    return 1
  fi
  local pid
  pid="$(cat "${PID_FILE}" 2>/dev/null || true)"
  [[ -n "${pid}" ]] || return 1
  kill -0 "${pid}" >/dev/null 2>&1
}

print_status() {
  ensure_runtime_dirs
  echo -e "${BOLD}Cleaner status${NC}"
  echo "  PID file: ${PID_FILE}"
  echo "  Log file: ${LOG_FILE}"
  if is_running; then
    local pid
    pid="$(cat "${PID_FILE}")"
    echo -e "  Daemon: ${GREEN}RUNNING${NC} (pid=${pid})"
    if command -v ps >/dev/null 2>&1; then
      ps -p "${pid}" -o pid=,etime=,pcpu=,pmem=,command= 2>/dev/null | sed 's/^/  Process: /' || true
    fi
  else
    echo -e "  Daemon: ${YELLOW}STOPPED${NC}"
  fi
}

show_recent_log() {
  [[ -f "${LOG_FILE}" ]] || return 0
  echo ""
  echo -e "${BOLD}Recent log lines (${TAIL_LINES})${NC}"
  tail -n "${TAIL_LINES}" "${LOG_FILE}" | sed 's/^/  /'
}

disk_usage_percent() {
  df -P / | awk 'NR==2 {gsub("%","",$5); print $5}'
}

mem_usage_percent() {
  if command -v free >/dev/null 2>&1; then
    free | awk '/Mem:/ {if ($2>0) printf "%.0f", ($3/$2)*100; else print 0}'
    return 0
  fi
  echo 0
}

swap_usage_percent() {
  if command -v free >/dev/null 2>&1; then
    free | awk '/Swap:/ {if ($2>0) printf "%.0f", ($3/$2)*100; else print 0}'
    return 0
  fi
  echo 0
}

monitor_once() {
  require_docker
  local disk mem swap unhealthy_count total_running
  disk="$(disk_usage_percent)"
  mem="$(mem_usage_percent)"
  swap="$(swap_usage_percent)"

  total_running="$("${DOCKER_CMD[@]}" ps -q | wc -l | tr -d ' ')"
  unhealthy_count=0

  local names name health
  names="$("${DOCKER_CMD[@]}" ps --format '{{.Names}}')"
  if [[ -n "${names}" ]]; then
    while IFS= read -r name; do
      [[ -n "${name}" ]] || continue
      health="$("${DOCKER_CMD[@]}" inspect -f '{{if .State.Health}}{{.State.Health.Status}}{{else}}none{{end}}' "${name}" 2>/dev/null || echo unknown)"
      if [[ "${health}" == "unhealthy" ]]; then
        unhealthy_count=$((unhealthy_count + 1))
        log_warn "Container unhealthy: ${name}"
      fi
    done <<< "${names}"
  fi

  log_info "Resource snapshot: disk=${disk}% mem=${mem}% swap=${swap}% running_containers=${total_running} unhealthy=${unhealthy_count}"

  if [[ "${disk}" -ge "${MAX_DISK_PERCENT}" ]]; then
    log_warn "Disk usage is above threshold (${disk}% >= ${MAX_DISK_PERCENT}%)."
  fi
  if [[ "${mem}" -ge "${MAX_MEM_PERCENT}" ]]; then
    log_warn "Memory usage is above threshold (${mem}% >= ${MAX_MEM_PERCENT}%)."
  fi
  if [[ "${swap}" -ge "${MAX_SWAP_PERCENT}" ]]; then
    log_warn "Swap usage is above threshold (${swap}% >= ${MAX_SWAP_PERCENT}%)."
  fi

  log_info "Top container memory usage:"
  "${DOCKER_CMD[@]}" stats --no-stream --format '  - {{.Name}} | mem={{.MemUsage}} | cpu={{.CPUPerc}}' | head -n 8 | while IFS= read -r line; do
    log_plain "INFO" "${line}"
    [[ "${QUIET}" == "true" ]] || echo "${line}"
  done
}

cleanup_once() {
  if ! resolve_docker_command; then
    log_warn "Docker daemon is unavailable; running only the explicitly requested safe host cleanup."
    cleanup_host_files
    log_info "Host-only cleanup finished while Docker remains unavailable."
    return 0
  fi
  log_info "Starting safe cleanup run."
  log_info "Docker access mode: ${DOCKER_CMD[*]}"
  log_info "Before cleanup: $("${DOCKER_CMD[@]}" system df | tr '\n' '; ' | sed 's/; $//')"

  run_cmd "${DOCKER_CMD[@]}" image prune -f --filter "until=${IMAGE_RETAIN_HOURS}h" >/dev/null
  log_ok "Pruned dangling/unused images older than ${IMAGE_RETAIN_HOURS}h."

  local builder_prune_args=(builder prune -f --filter "until=${BUILD_CACHE_RETAIN_HOURS}h")
  if [[ "${BUILDER_PRUNE_ALL}" == "true" ]]; then
    builder_prune_args=(builder prune -a -f --filter "until=${BUILD_CACHE_RETAIN_HOURS}h")
  fi
  run_cmd "${DOCKER_CMD[@]}" "${builder_prune_args[@]}" >/dev/null
  if [[ "${BUILDER_PRUNE_ALL}" == "true" ]]; then
    log_ok "Pruned all unused build cache older than ${BUILD_CACHE_RETAIN_HOURS}h."
  else
    log_ok "Pruned dangling build cache older than ${BUILD_CACHE_RETAIN_HOURS}h."
  fi

  run_cmd "${DOCKER_CMD[@]}" container prune -f --filter "until=${CONTAINER_RETAIN_HOURS}h" >/dev/null
  log_ok "Pruned stopped containers older than ${CONTAINER_RETAIN_HOURS}h."

  run_cmd "${DOCKER_CMD[@]}" network prune -f --filter "until=${NETWORK_RETAIN_HOURS}h" >/dev/null
  log_ok "Pruned unused networks older than ${NETWORK_RETAIN_HOURS}h."

  if [[ "${PRUNE_VOLUMES}" == "true" ]]; then
    run_cmd "${DOCKER_CMD[@]}" volume prune -f >/dev/null
    log_ok "Pruned unused volumes."
  fi

  if [[ "${AGGRESSIVE}" == "true" ]]; then
    run_cmd "${DOCKER_CMD[@]}" image prune -a -f >/dev/null
    log_ok "Aggressive image prune completed."
  fi

  cleanup_host_files

  local disk_now
  disk_now="$(disk_usage_percent)"
  log_info "After cleanup disk usage: ${disk_now}%"
  log_info "After cleanup: $("${DOCKER_CMD[@]}" system df | tr '\n' '; ' | sed 's/; $//')"
}

run_cycle() {
  print_header
  log_info "Cycle started (interval=${INTERVAL_SECONDS}s)."
  if resolve_docker_command; then
    monitor_once
  else
    log_warn "Docker daemon is unavailable; skipping Docker monitoring for this cycle."
  fi
  cleanup_once
  log_ok "Cycle finished."
}

daemon_loop() {
  trap 'log_warn "Received termination signal. Exiting daemon loop."; rm -f "${PID_FILE}"; exit 0' INT TERM
  echo "$$" > "${PID_FILE}"
  log_info "Daemon started with pid=$$"
  while true; do
    run_cycle
    log_info "Sleeping for ${INTERVAL_SECONDS}s"
    sleep "${INTERVAL_SECONDS}"
  done
}

start_daemon() {
  ensure_runtime_dirs
  if is_running; then
    log_warn "Cleaner daemon is already running."
    print_status
    echo ""
    echo "To stop it: $0 stop"
    return 0
  fi
  log_info "Starting cleaner daemon in background."
  if [[ "${DRY_RUN}" == "true" ]]; then
    log_info "DRY-RUN: daemon start skipped."
    return 0
  fi
  nohup "$0" daemon \
    --interval "${INTERVAL_SECONDS}" \
    --image-retain-hours "${IMAGE_RETAIN_HOURS}" \
    --build-cache-retain-hours "${BUILD_CACHE_RETAIN_HOURS}" \
    --container-retain-hours "${CONTAINER_RETAIN_HOURS}" \
    --network-retain-hours "${NETWORK_RETAIN_HOURS}" \
    --max-disk-percent "${MAX_DISK_PERCENT}" \
    --max-mem-percent "${MAX_MEM_PERCENT}" \
    --max-swap-percent "${MAX_SWAP_PERCENT}" \
    --workspace-dir "${WORKSPACE_DIR}" \
    --tmp-retain-hours "${HOST_TMP_RETAIN_HOURS}" \
    --log-file "${LOG_FILE}" \
    --pid-file "${PID_FILE}" \
    $( [[ "${BUILDER_PRUNE_ALL}" == "true" ]] && echo "--builder-prune-all" ) \
    $( [[ "${PRUNE_VOLUMES}" == "true" ]] && echo "--prune-volumes" ) \
    $( [[ "${AGGRESSIVE}" == "true" ]] && echo "--aggressive" ) \
    $( [[ "${CLEAN_WORKSPACE_TMP}" == "true" ]] && echo "--clean-workspace-tmp" ) \
    $( [[ "${TRUNCATE_NGINX_LOGS}" == "true" ]] && echo "--truncate-nginx-logs" ) \
    $( [[ "${APT_CLEAN}" == "true" ]] && echo "--apt-clean" ) \
    $( [[ -n "${JOURNAL_VACUUM_SIZE}" ]] && echo "--journal-vacuum-size ${JOURNAL_VACUUM_SIZE}" ) \
    $( [[ "${QUIET}" == "true" ]] && echo "--quiet" ) \
    > /dev/null 2>&1 &
  sleep 1
  if is_running; then
    log_ok "Cleaner daemon started successfully."
    print_status
  else
    log_error "Failed to start cleaner daemon."
    exit 1
  fi
}

stop_daemon() {
  if ! is_running; then
    log_warn "Cleaner daemon is not running."
    rm -f "${PID_FILE}" 2>/dev/null || true
    return 0
  fi
  local pid
  pid="$(cat "${PID_FILE}")"
  log_info "Stopping cleaner daemon pid=${pid}"
  kill "${pid}" >/dev/null 2>&1 || true
  for _ in $(seq 1 20); do
    if ! kill -0 "${pid}" >/dev/null 2>&1; then
      break
    fi
    sleep 0.5
  done
  if kill -0 "${pid}" >/dev/null 2>&1; then
    log_warn "Process still alive, sending SIGKILL."
    kill -9 "${pid}" >/dev/null 2>&1 || true
  fi
  rm -f "${PID_FILE}" 2>/dev/null || true
  log_ok "Cleaner daemon stopped."
}

usage() {
  cat <<EOF
OnlineShop Cleaner & Monitor

Usage:
  $0 <command> [options]

Commands:
  once              Run one monitoring + cleanup cycle
  monitor           Run monitoring only (no cleanup)
  start             Start periodic daemon
  stop              Stop periodic daemon
  status            Show daemon status and recent logs
  daemon            Internal command used by start
  help              Show this help

Options:
  --interval <sec>                    Loop interval in seconds (default: ${INTERVAL_SECONDS})
  --image-retain-hours <hours>        Keep images newer than this (default: ${IMAGE_RETAIN_HOURS})
  --build-cache-retain-hours <hours>  Keep build cache newer than this (default: ${BUILD_CACHE_RETAIN_HOURS})
  --container-retain-hours <hours>    Keep stopped containers newer than this (default: ${CONTAINER_RETAIN_HOURS})
  --network-retain-hours <hours>      Keep networks newer than this (default: ${NETWORK_RETAIN_HOURS})
  --max-disk-percent <n>              Warning threshold for disk percent (default: ${MAX_DISK_PERCENT})
  --max-mem-percent <n>               Warning threshold for memory percent (default: ${MAX_MEM_PERCENT})
  --max-swap-percent <n>              Warning threshold for swap percent (default: ${MAX_SWAP_PERCENT})
  --workspace-dir <path>              Workspace path for host cleanup (default: ${WORKSPACE_DIR})
  --tmp-retain-hours <hours>          Retain workspace tmp artifacts newer than this (default: ${HOST_TMP_RETAIN_HOURS})
  --log-file <path>                   Log file path (default: ${LOG_FILE})
  --pid-file <path>                   PID file path (default: ${PID_FILE})
  --tail <n>                          Lines to show on status (default: ${TAIL_LINES})
  --builder-prune-all                 Prune all unused build cache, not only dangling cache
  --prune-volumes                     Also prune unused docker volumes
  --aggressive                        Also run docker image prune -a
  --host-cleanup                      Enable safe host cleanup bundle
  --clean-workspace-tmp               Remove old workspace tmp build artifacts and patch/tmp files
  --truncate-nginx-logs               Truncate workspace infrastructure nginx access/error logs
  --apt-clean                         Clean apt package cache
  --journal-vacuum-size <size>        Vacuum system journal to a bounded size
  --dry-run                           Print commands without changing anything
  --quiet                             Minimal console output
  -h, --help                          Show help

Examples:
  $0 once
  $0 start --interval 900
  $0 status --tail 50
  $0 stop
EOF
}

COMMAND="${1:-help}"
if [[ $# -gt 0 ]]; then
  shift
fi

while [[ $# -gt 0 ]]; do
  case "$1" in
    --interval) INTERVAL_SECONDS="$2"; shift 2 ;;
    --image-retain-hours) IMAGE_RETAIN_HOURS="$2"; shift 2 ;;
    --build-cache-retain-hours) BUILD_CACHE_RETAIN_HOURS="$2"; shift 2 ;;
    --container-retain-hours) CONTAINER_RETAIN_HOURS="$2"; shift 2 ;;
    --network-retain-hours) NETWORK_RETAIN_HOURS="$2"; shift 2 ;;
    --max-disk-percent) MAX_DISK_PERCENT="$2"; shift 2 ;;
    --max-mem-percent) MAX_MEM_PERCENT="$2"; shift 2 ;;
    --max-swap-percent) MAX_SWAP_PERCENT="$2"; shift 2 ;;
    --workspace-dir) WORKSPACE_DIR="$2"; shift 2 ;;
    --tmp-retain-hours) HOST_TMP_RETAIN_HOURS="$2"; shift 2 ;;
    --log-file) LOG_FILE="$2"; shift 2 ;;
    --pid-file) PID_FILE="$2"; shift 2 ;;
    --tail) TAIL_LINES="$2"; shift 2 ;;
    --builder-prune-all) BUILDER_PRUNE_ALL=true; shift ;;
    --prune-volumes) PRUNE_VOLUMES=true; shift ;;
    --aggressive) AGGRESSIVE=true; shift ;;
    --host-cleanup) CLEAN_WORKSPACE_TMP=true; TRUNCATE_NGINX_LOGS=true; APT_CLEAN=true; shift ;;
    --clean-workspace-tmp) CLEAN_WORKSPACE_TMP=true; shift ;;
    --truncate-nginx-logs) TRUNCATE_NGINX_LOGS=true; shift ;;
    --apt-clean) APT_CLEAN=true; shift ;;
    --journal-vacuum-size) JOURNAL_VACUUM_SIZE="$2"; shift 2 ;;
    --dry-run) DRY_RUN=true; shift ;;
    --quiet) QUIET=true; shift ;;
    -h|--help) usage; exit 0 ;;
    *)
      log_error "Unknown option: $1"
      usage
      exit 1
      ;;
  esac
done

ensure_runtime_dirs

case "${COMMAND}" in
  once)
    require_cmds
    run_cycle
    ;;
  monitor)
    require_cmds
    print_header
    monitor_once
    ;;
  start)
    require_cmds
    start_daemon
    ;;
  stop)
    stop_daemon
    ;;
  status)
    print_status
    show_recent_log
    ;;
  daemon)
    require_cmds
    daemon_loop
    ;;
  help)
    usage
    ;;
  *)
    log_error "Unknown command: ${COMMAND}"
    usage
    exit 1
    ;;
esac
