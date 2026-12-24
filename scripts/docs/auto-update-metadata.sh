#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT_DIR"

if [[ "${1:-}" != "--staged" ]]; then
  echo "Usage: $0 --staged"
  exit 1
fi

current_date="$(date +%F)"

sed_in_place() {
  local expr="$1"
  local target="$2"
  if sed --version >/dev/null 2>&1; then
    sed -i -E "$expr" "$target"
  else
    sed -i '' -E "$expr" "$target"
  fi
}

staged_md="$(git diff --cached --name-only | grep -E '\.md$' || true)"

if [[ -z "$staged_md" ]]; then
  echo "No staged markdown files for metadata update."
  exit 0
fi

while IFS= read -r file; do
  [[ -f "$file" ]] || continue
  if grep -q '^Last Updated:' "$file"; then
    sed_in_place "s/^Last Updated:.*/Last Updated: ${current_date}/" "$file"
    git add "$file"
  fi
  if grep -q '^آخرین به‌روزرسانی:' "$file"; then
    sed_in_place "s/^آخرین به‌روزرسانی:.*/آخرین به‌روزرسانی: ${current_date}/" "$file"
    git add "$file"
  fi
done <<< "$staged_md"

echo "Metadata auto-update completed for staged markdown files."
