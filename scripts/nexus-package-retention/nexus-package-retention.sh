#!/usr/bin/env bash
set -euo pipefail

BASE="${NEXUS_BASE_URL:-http://198.51.100.155:8081}"
REPOS="${NEXUS_REPOSITORIES:-nuget.org-proxy,npm-proxy}"
USER_NAME="${NEXUS_USER:-}"
PASSWORD="${NEXUS_PASS:-}"
DAYS=180
DRY_RUN=true
YES=false

usage() { echo "Usage: $0 [--nexus-url URL] [--repos CSV] [--older-than DAYS] [--apply] [--yes] [--report FILE]"; }
api() { if [[ -n "$USER_NAME" && -n "$PASSWORD" ]]; then curl -fsS -u "$USER_NAME:$PASSWORD" "$@"; else curl -fsS "$@"; fi; }
valid_repo() { [[ "$1" == "nuget.org-proxy" || "$1" == "npm-proxy" ]]; }
epoch_days_ago() {
  if date -d "-$1 days" +%s >/dev/null 2>&1; then
    date -d "-$1 days" +%s
  else
    date -v "-$1"d +%s
  fi
}
parse_epoch() {
  local value="$1" compact
  if date -d "$value" +%s >/dev/null 2>&1; then
    date -d "$value" +%s
  else
    compact="$(sed -E 's/\.[0-9]+(Z|[+-][0-9]{2}:[0-9]{2})$//; s/(Z|[+-][0-9]{2}:[0-9]{2})$//' <<<"$value")"
    date -j -f "%Y-%m-%dT%H:%M:%S" "$compact" +%s
  fi
}
rows() {
  local repo="$1" token="" body
  while :; do
    if [[ -n "$token" ]]; then body="$(api -G "$BASE/service/rest/v1/components" --data-urlencode "repository=$repo" --data-urlencode "continuationToken=$token")"; else body="$(api -G "$BASE/service/rest/v1/components" --data-urlencode "repository=$repo")"; fi
    jq -r '.items[]? | [(.id//""),(.name//""),(.version//""),([.assets[]?.lastModified]|max//""),([.assets[]?.fileSize//0]|add//0)] | @tsv' <<<"$body"
    token="$(jq -r '.continuationToken//empty' <<<"$body")"
    [[ -n "$token" ]] || break
  done
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --nexus-url) BASE="${2:?missing URL}"; shift 2 ;;
    --repos) REPOS="${2:?missing CSV}"; shift 2 ;;
    --older-than) DAYS="${2:?missing days}"; shift 2 ;;
    --apply) DRY_RUN=false; shift ;;
    --yes|-y) YES=true; shift ;;
    --report) REPORT="${2:?missing file}"; shift 2 ;;
    --help|-h) usage; exit 0 ;;
    *) echo "Unknown option: $1" >&2; usage; exit 1 ;;
  esac
done

command -v curl >/dev/null && command -v jq >/dev/null || { echo "curl and jq are required" >&2; exit 1; }
[[ "$DAYS" =~ ^[0-9]+$ ]] || { echo "--older-than must be numeric" >&2; exit 1; }
cutoff="$(epoch_days_ago "$DAYS")"
if [[ "$DRY_RUN" == false && "$YES" == false ]]; then read -r -p "Delete old proxy components? [y/N] " answer; [[ "$answer" =~ ^[Yy]$ ]] || exit 0; fi
[[ -n "${REPORT:-}" ]] && printf 'repository\tid\tname\tversion\tlast_modified\tsize_bytes\taction\n' >"$REPORT"
candidate_file="$(mktemp -t nexus-package-retention.XXXXXX)"
trap 'rm -f "$candidate_file"' EXIT
for repo in ${REPOS//,/ }; do
  valid_repo "$repo" || { echo "Refusing non-proxy repository: $repo" >&2; exit 1; }
  while IFS=$'\t' read -r id name version modified size; do
    [[ -n "$id" && -n "$modified" ]] || continue
    modified_epoch="$(parse_epoch "$modified" 2>/dev/null || echo 0)"
    [[ "$modified_epoch" -gt 0 && "$modified_epoch" -lt "$cutoff" ]] || continue
    printf '%s\t%s\t%s\t%s\t%s\n' "$repo" "$id" "$name" "$version" "$modified" >>"$candidate_file"
    if [[ "$DRY_RUN" == true ]]; then
      line="$repo\t$id\t$name\t$version\t$modified\t$size\tdry-run"
      printf '%b\n' "$line"
      [[ -n "${REPORT:-}" ]] && printf '%b\n' "$line" >>"$REPORT"
    fi
  done < <(rows "$repo")
done
if [[ "$DRY_RUN" == false ]]; then
  while IFS=$'\t' read -r repo id name version modified; do
    code="$(api -sS -o /dev/null -w '%{http_code}' -X DELETE "$BASE/service/rest/v1/components/$id" || echo 000)"
    action=deleted
    [[ "$code" == 404 ]] && action=already-absent
    [[ "$code" =~ ^2 ]] || [[ "$code" == 404 ]] || action="failed-$code"
    line="$repo\t$id\t$name\t$version\t$modified\t0\t$action"
    printf '%b\n' "$line"
    [[ -n "${REPORT:-}" ]] && printf '%b\n' "$line" >>"$REPORT"
  done <"$candidate_file"
fi
echo "Finished. Nexus blob cleanup/compact must be run separately after verification."
