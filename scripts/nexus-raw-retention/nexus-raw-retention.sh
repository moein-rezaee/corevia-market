#!/usr/bin/env bash
# ╔══════════════════════════════════════════════════════════════════════════════╗
# ║              OnlineShop - Nexus Raw Package/Installer Retention Tool        ║
# ║                                                                              ║
# ║  Keep only the latest N versions per package+platform in a Nexus "raw"      ║
# ║  hosted repository (installers, service packages, etc.) and delete older    ║
# ║  components. A "group" is a component's path with its version segment      ║
# ║  removed, so /a/b/<version>/win-x64/x.zip and /a/b/<version2>/win-x64/y.zip ║
# ║  are recognized as the same package+platform regardless of naming depth.    ║
# ║  Usage: ./nexus-raw-retention.sh [options]                                  ║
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
  exit 1
fi

SCRIPT_NAME="$(basename "$0")"

NEXUS_BASE_URL="${NEXUS_BASE_URL:-http://198.51.100.155:8081}"
NEXUS_REPOSITORY="${NEXUS_REPOSITORY:-raw-installers-hosted}"
KEEP_COUNT="${KEEP_COUNT:-2}"
MIN_SIZE_BYTES="${MIN_SIZE_BYTES:-0}"

NEXUS_USERNAME="${NEXUS_USERNAME:-}"
NEXUS_PASSWORD="${NEXUS_PASSWORD:-}"

DRY_RUN=1
ASSUME_YES=0
VERBOSE=0

RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
BLUE='\033[0;34m'
CYAN='\033[0;36m'
WHITE='\033[1;37m'
BOLD='\033[1m'
NC='\033[0m'

print_usage() {
  cat <<EOF
Usage: $SCRIPT_NAME [options]

Delete old versions from a Nexus raw hosted repository, keeping only the
latest N versions per package+platform group. A group is identified by a
component's path with the semantic-version path segment removed, so this
works for any depth of prefix (installers/v1/<app>/<ver>/<platform>/...,
packages/v1/services/<app>/<ver>/<platform>/..., etc.).

Options:
  --nexus-base-url URL   Nexus API base URL (default: $NEXUS_BASE_URL)
  --repository NAME      Nexus raw hosted repository (default: $NEXUS_REPOSITORY)
  --keep N               Versions to keep per group (default: $KEEP_COUNT)
  --min-size-bytes N     Only report/delete groups whose total size >= N bytes (default: 0 = all)
  --apply                Actually delete (default is dry-run/report only)
  -y, --yes              Skip confirmation prompt when --apply is used
  -v, --verbose          Verbose output
  -h, --help             Show this help

Environment Variables:
  NEXUS_BASE_URL, NEXUS_REPOSITORY, KEEP_COUNT, MIN_SIZE_BYTES
  NEXUS_USERNAME, NEXUS_PASSWORD   Required for Nexus access

Examples:
  ./$SCRIPT_NAME --keep 2
  NEXUS_USERNAME=admin NEXUS_PASSWORD=*** ./$SCRIPT_NAME --keep 2 --apply -y
EOF
}

log_info() { echo -e "${BLUE}[i]${NC} $*"; }
log_ok() { echo -e "${GREEN}[OK]${NC} $*"; }
log_warn() { echo -e "${YELLOW}[!]${NC} $*" >&2; }
log_err() { echo -e "${RED}[x]${NC} $*" >&2; }

while [[ $# -gt 0 ]]; do
  case "$1" in
    --nexus-base-url) NEXUS_BASE_URL="$2"; shift 2 ;;
    --repository) NEXUS_REPOSITORY="$2"; shift 2 ;;
    --keep) KEEP_COUNT="$2"; shift 2 ;;
    --min-size-bytes) MIN_SIZE_BYTES="$2"; shift 2 ;;
    --apply) DRY_RUN=0; shift ;;
    -y|--yes) ASSUME_YES=1; shift ;;
    -v|--verbose) VERBOSE=1; shift ;;
    -h|--help) print_usage; exit 0 ;;
    *) log_err "Unknown option: $1"; print_usage; exit 1 ;;
  esac
done

command -v curl >/dev/null 2>&1 || { log_err "curl is required"; exit 1; }
command -v python3 >/dev/null 2>&1 || { log_err "python3 is required"; exit 1; }
if [[ -z "$NEXUS_USERNAME" || -z "$NEXUS_PASSWORD" ]]; then
  log_err "NEXUS_USERNAME and NEXUS_PASSWORD are required"
  exit 1
fi
if ! [[ "$KEEP_COUNT" =~ ^[0-9]+$ ]] || [[ "$KEEP_COUNT" -lt 1 ]]; then
  log_err "--keep must be an integer >= 1"
  exit 1
fi

NEXUS_BASE_URL="${NEXUS_BASE_URL%/}"

echo
echo -e "${CYAN}Nexus Raw Retention${NC} — repository=${WHITE}${NEXUS_REPOSITORY}${NC} keep=${WHITE}${KEEP_COUNT}${NC} mode=${WHITE}$([[ $DRY_RUN -eq 1 ]] && echo DRY-RUN || echo APPLY)${NC}"
echo

PLAN_JSON="$(mktemp -t nexus-raw-retention-plan.XXXXXX.json)"
trap 'rm -f "$PLAN_JSON"' EXIT

NEXUS_BASE_URL="$NEXUS_BASE_URL" NEXUS_REPOSITORY="$NEXUS_REPOSITORY" \
NEXUS_USERNAME="$NEXUS_USERNAME" NEXUS_PASSWORD="$NEXUS_PASSWORD" \
MIN_SIZE_BYTES="$MIN_SIZE_BYTES" KEEP_COUNT="$KEEP_COUNT" \
python3 <<'PYEOF' > "$PLAN_JSON"
import urllib.request, base64, json, re, os
from collections import defaultdict

base = os.environ["NEXUS_BASE_URL"]
repo = os.environ["NEXUS_REPOSITORY"]
user = os.environ["NEXUS_USERNAME"]
pw = os.environ["NEXUS_PASSWORD"]
min_size = int(os.environ.get("MIN_SIZE_BYTES", "0"))
keep = int(os.environ["KEEP_COUNT"])

auth = base64.b64encode(f"{user}:{pw}".encode()).decode()

def api(url):
    req = urllib.request.Request(url, headers={"Authorization": f"Basic {auth}"})
    return json.loads(urllib.request.urlopen(req).read())

items = []
token = None
while True:
    url = f"{base}/service/rest/v1/search?repository={repo}" + (f"&continuationToken={token}" if token else "")
    d = api(url)
    items.extend(d.get("items", []))
    token = d.get("continuationToken")
    if not token:
        break

# Match a semver-ish path segment: 1.2.3, 1.2.3-beta.1, v1.2.3, etc.
VER_RE = re.compile(r"^v?\d+\.\d+\.\d+(?:[.-][0-9A-Za-z.-]+)?$")

def semver_key(v):
    core = re.sub(r"^v", "", v)
    core = re.split(r"[+-]", core, 1)[0]
    parts = core.split(".")
    nums = []
    for p in parts[:3]:
        try:
            nums.append(int(p))
        except ValueError:
            nums.append(0)
    while len(nums) < 3:
        nums.append(0)
    return tuple(nums)

groups = defaultdict(dict)  # group_key -> version -> {"id":..., "size":..., "names":[...]}

for item in items:
    name = item.get("name", "")
    comp_id = item.get("id")
    segs = name.strip("/").split("/")
    ver_idx = None
    for i, s in enumerate(segs):
        if VER_RE.match(s):
            ver_idx = i
            break
    if ver_idx is None:
        continue
    version = segs[ver_idx]
    group_key = "/".join(segs[:ver_idx] + segs[ver_idx + 1:])
    size = sum(a.get("fileSize", 0) or 0 for a in item.get("assets", []))
    g = groups[group_key]
    if version not in g:
        g[version] = {"id": comp_id, "size": 0, "names": []}
    g[version]["size"] += size
    g[version]["names"].append(name)

plan = []
for group_key, versions in groups.items():
    total_size = sum(v["size"] for v in versions.values())
    if total_size < min_size:
        continue
    ordered = sorted(versions.keys(), key=semver_key, reverse=True)
    keep_versions = ordered[:keep]
    delete_versions = ordered[keep:]
    plan.append({
        "group": group_key,
        "total_versions": len(ordered),
        "total_size": total_size,
        "keep": keep_versions,
        "delete": [
            {"version": v, "id": versions[v]["id"], "size": versions[v]["size"], "names": versions[v]["names"]}
            for v in delete_versions
        ],
    })

plan.sort(key=lambda p: -sum(d["size"] for d in p["delete"]))
print(json.dumps(plan))
PYEOF

python3 <<PYEOF
import json
plan = json.load(open("$PLAN_JSON"))
total_delete_bytes = 0
total_delete_count = 0
for p in plan:
    if not p["delete"]:
        continue
    freed = sum(d["size"] for d in p["delete"])
    total_delete_bytes += freed
    total_delete_count += len(p["delete"])
    print(f"  {p['group']}")
    print(f"    total versions: {p['total_versions']}  keep: {', '.join(p['keep'])}")
    print(f"    delete ({len(p['delete'])}): {', '.join(d['version'] for d in p['delete'])}")
    print(f"    would free: {freed/1e9:.3f} GB")
    print()
print(f"TOTAL: {total_delete_count} old versions across {sum(1 for p in plan if p['delete'])} groups, {total_delete_bytes/1e9:.3f} GB would be freed")
PYEOF

if [[ "$DRY_RUN" -eq 1 ]]; then
  echo
  log_info "Dry-run only. Re-run with --apply -y to actually delete the versions listed above."
  exit 0
fi

if [[ "$ASSUME_YES" -ne 1 ]]; then
  echo
  read -r -p "Delete the old versions listed above? [y/N] " answer
  [[ "$answer" == "y" || "$answer" == "Y" ]] || { log_warn "Cancelled by user."; exit 0; }
fi

echo
log_info "Deleting..."
NEXUS_BASE_URL="$NEXUS_BASE_URL" NEXUS_USERNAME="$NEXUS_USERNAME" NEXUS_PASSWORD="$NEXUS_PASSWORD" python3 <<PYEOF
import json, os, urllib.request, base64
base = os.environ["NEXUS_BASE_URL"]
user = os.environ["NEXUS_USERNAME"]
pw = os.environ["NEXUS_PASSWORD"]
auth = base64.b64encode(f"{user}:{pw}".encode()).decode()
plan = json.load(open("$PLAN_JSON"))
deleted = 0
failed = 0
for p in plan:
    for d in p["delete"]:
        req = urllib.request.Request(f"{base}/service/rest/v1/components/{d['id']}", headers={"Authorization": f"Basic {auth}"}, method="DELETE")
        try:
            urllib.request.urlopen(req)
            deleted += 1
        except Exception as e:
            failed += 1
            print(f"  FAILED to delete {p['group']} {d['version']} ({d['id']}): {e}")
print(f"Deleted {deleted} component(s), {failed} failure(s).")
PYEOF

log_ok "Retention execution completed. Nexus blob cleanup/compact tasks reclaim disk on their own schedule."
