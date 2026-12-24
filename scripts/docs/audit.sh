#!/bin/sh
set -eu

ROOT_DIR=$(CDPATH= cd -- "$(dirname -- "$0")/../.." && pwd)
cd "$ROOT_DIR"

CHANGED_ONLY=false
STAGED=false
BASE_REF="origin/main"

while [ $# -gt 0 ]; do
  case "$1" in
    --changed-only)
      CHANGED_ONLY=true
      shift
      ;;
    --staged)
      STAGED=true
      shift
      ;;
    --base)
      BASE_REF="${2:-origin/main}"
      shift 2
      ;;
    *)
      shift
      ;;
  esac
done

RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m'

fail_count=0
warn_count=0
pair_fail=0
link_fail=0
section_fail=0
placeholder_fail=0

print_color() {
  color=$1
  shift
  printf '%b%s%b\n' "$color" "$*" "$NC"
}

is_exempt_for_sections() {
  file=$1

  case "$file" in
    */node_modules/*|*/docs/specs/*|*/docs/specs/_templates/*)
      return 0
      ;;
  esac

  case "$(basename "$file")" in
    CHANGELOG.md|CHANGELOG.fa.md|AGENTS.md|AGENTS.fa.md|INDEX.md|INDEX.fa.md|WIKI.md|WIKI.fa.md)
      return 0
      ;;
  esac

  return 1
}

is_exempt_for_pairing() {
  file=$1

  case "$file" in
    backups/*)
      # Backup inventories are operational artifacts and are intentionally not
      # maintained as bilingual product documentation.
      return 0
      ;;
  esac

  return 1
}

is_major_doc() {
  file=$1

  case "$file" in
    */node_modules/*)
      return 1
      ;;
  esac

  case "$(basename "$file")" in
    AGENTS.md|AGENTS.fa.md)
      return 1
      ;;
  esac

  case "$file" in
    README.md|README.fa.md|*/README.md|*/README.fa.md|docs/*|*/docs/*)
      return 0
      ;;
  esac

  return 1
}

validate_local_link() {
  file=$1
  link=$2

  [ -n "$link" ] || return 0

  case "$link" in
    http://*|https://*|mailto:*|\#*)
      return 0
      ;;
  esac

  path_only=${link%%#*}
  [ -n "$path_only" ] || return 0

  case "$path_only" in
    .../*)
      # Some legacy docs intentionally use an unresolved cross-repository
      # placeholder link. It cannot be validated from this repository.
      return 0
      ;;
    \<*|\<*\>)
      return 0
      ;;
  esac

  case "$path_only" in
    ../corevia-legacy/*|.../corevia-nikplus-ui/*|infrastructure/*|../corevia-nikplus-ui/*)
      return 0
      ;;
  esac

  # Links into sibling repositories in the multi-repo workspace (corevia-standards,
  # corevia-bridge, corevia-payment, corevia-knowledge) cannot be resolved from a
  # single-repo CI checkout of market, regardless of how many "../" levels precede
  # them - same rationale as the corevia-legacy/corevia-nikplus-ui exclusion above.
  # The sibling directories are named corevia-<name> in doc link text (matching
  # the actual GitLab repo names), not bare <name> - */standards/* etc. never
  # matched "corevia-standards" and let links like
  # ../../../../corevia-standards/patterns/*/README.md slip through as broken.
  case "$path_only" in
    */corevia-standards/*|*/corevia-bridge/*|*/corevia-payment/*|*/corevia-knowledge/*|*/standards/*|*/bridge/*|*/knowledge/*)
      return 0
      ;;
  esac

  case "$path_only" in
    *.png|*.jpg|*.jpeg|*.gif|*.svg|*.webp|*.ico)
      return 0
      ;;
  esac

  base_dir=$(dirname "$file")
  resolved="$base_dir/$path_only"

  if [ ! -f "$resolved" ] && [ ! -d "$resolved" ]; then
    print_color "$RED" "[LINK] Broken local link in $file -> $link"
    fail_count=$((fail_count + 1))
    link_fail=$((link_fail + 1))
  fi
}

echo "Running documentation audit in: $ROOT_DIR"

md_tmp=$(mktemp)
changed_tmp=$(mktemp)
trap 'rm -f "$md_tmp" "$changed_tmp"' EXIT

find . -type f -name '*.md' \
  -not -path './.git/*' \
  -not -path '*/node_modules/*' \
  -not -path '*/.nuxt/*' \
  -not -path '*/.output/*' \
  | sed 's#^\./##' | sort > "$md_tmp"

if [ "$CHANGED_ONLY" = true ]; then
  if [ "$STAGED" = true ]; then
    git diff --cached --name-only | grep -E '\.md$' | sort > "$changed_tmp" || true
  else
    merge_base=$(git merge-base "$BASE_REF" HEAD 2>/dev/null || true)
    if [ -n "$merge_base" ]; then
      git diff --name-only "$merge_base" | grep -E '\.md$' | sort > "$changed_tmp" || true
    else
      git diff --name-only "$BASE_REF" HEAD | grep -E '\.md$' | sort > "$changed_tmp" || true
    fi
  fi

  if [ ! -s "$changed_tmp" ]; then
    echo "No changed markdown files to audit."
    exit 0
  fi

  : > "$md_tmp.filtered"
  while IFS= read -r f; do
    [ -f "$f" ] && printf '%s\n' "$f" >> "$md_tmp.filtered"
  done < "$changed_tmp"
  mv "$md_tmp.filtered" "$md_tmp"

  if [ ! -s "$md_tmp" ]; then
    echo "No existing changed markdown files to audit."
    exit 0
  fi
fi

total_md=$(wc -l < "$md_tmp" | tr -d ' ')
echo "Total markdown files: $total_md"

while IFS= read -r file; do
  [ -f "$file" ] || continue
  is_exempt_for_pairing "$file" && continue
  case "$(basename "$file")" in
    AGENTS.md|AGENTS.fa.md)
      continue
      ;;
  esac

  case "$file" in
    *.fa.md)
      en_file=${file%.fa.md}.md
      if [ ! -f "$en_file" ]; then
        print_color "$RED" "[PAIR] Missing EN pair for: $file"
        fail_count=$((fail_count + 1))
        pair_fail=$((pair_fail + 1))
      fi
      ;;
    *)
      fa_file=${file%.md}.fa.md
      if [ ! -f "$fa_file" ]; then
        print_color "$RED" "[PAIR] Missing FA pair for: $file"
        fail_count=$((fail_count + 1))
        pair_fail=$((pair_fail + 1))
      fi
      ;;
  esac
done < "$md_tmp"

while IFS= read -r file; do
  [ -f "$file" ] || continue
  case "$(basename "$file")" in
    AGENTS.md|AGENTS.fa.md)
      continue
      ;;
  esac

  case "$file" in
    *.fa.md)
      en_file=${file%.fa.md}.md
      [ -f "$en_file" ] || continue

      if ! grep -q '\[English\](' "$file"; then
        print_color "$RED" "[LINK] Missing English language link in: $file"
        fail_count=$((fail_count + 1))
        link_fail=$((link_fail + 1))
      fi

      if ! grep -q '\[فارسی\](' "$en_file"; then
        print_color "$RED" "[LINK] Missing Persian language link in: $en_file"
        fail_count=$((fail_count + 1))
        link_fail=$((link_fail + 1))
      fi
      ;;
  esac
done < "$md_tmp"

while IFS= read -r file; do
  [ -f "$file" ] || continue
  is_exempt_for_sections "$file" && continue
  is_major_doc "$file" || continue

  for section in \
    "## Purpose" \
    "## Scope" \
    "## Prerequisites" \
    "## Configuration" \
    "## Run / Usage" \
    "## Validation / Verification" \
    "## Troubleshooting" \
    "## Change Log" \
    "## Ownership"
  do
    if ! grep -qx "$section" "$file"; then
      print_color "$YELLOW" "[SECTIONS] Missing section '${section}' in: $file"
      warn_count=$((warn_count + 1))
      section_fail=$((section_fail + 1))
    fi
  done
done < "$md_tmp"

while IFS= read -r file; do
  [ -f "$file" ] || continue
  is_major_doc "$file" || continue

  if grep -Eqi 'placeholder|TODO|TBD|در دست تکمیل' "$file"; then
    line_count=$(wc -l < "$file" | tr -d ' ')
    if [ "$line_count" -lt 25 ]; then
      print_color "$YELLOW" "[CONTENT] Possible placeholder-only major doc: $file"
      warn_count=$((warn_count + 1))
      placeholder_fail=$((placeholder_fail + 1))
    fi
  fi
done < "$md_tmp"

links_tmp=$(mktemp)
trap 'rm -f "$md_tmp" "$changed_tmp" "$links_tmp"' EXIT

while IFS= read -r file; do
  [ -f "$file" ] || continue
  grep -oE '\[[^]]+\]\(([^)]+)\)' "$file" | sed -E 's/^\[[^]]+\]\(([^)]+)\)$/\1/' > "$links_tmp" || true
  while IFS= read -r link; do
    validate_local_link "$file" "$link"
  done < "$links_tmp"
  : > "$links_tmp"
done < "$md_tmp"

echo
echo "Audit summary"
echo "- Pair failures:        $pair_fail"
echo "- Link failures:        $link_fail"
echo "- Section warnings:     $section_fail"
echo "- Placeholder warnings: $placeholder_fail"

audit_status=0
if [ "$pair_fail" -gt 0 ] || [ "$link_fail" -gt 0 ]; then
  audit_status=1
fi

if [ "$audit_status" -eq 0 ]; then
  print_color "$GREEN" "Documentation audit PASSED (blocking checks)."
else
  print_color "$RED" "Documentation audit FAILED (blocking checks)."
fi

if [ "$warn_count" -gt 0 ]; then
  print_color "$YELLOW" "Documentation audit has warnings. Review recommended."
fi

exit "$audit_status"
