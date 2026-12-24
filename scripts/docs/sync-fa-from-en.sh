#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT_DIR"

synced=0
skipped=0

mapfile -t fa_files < <(rg --files -g '*.fa.md' -g '!**/node_modules/**' | sort)

for fa in "${fa_files[@]}"; do
  en="${fa%.fa.md}.md"
  [[ -f "$en" ]] || { skipped=$((skipped + 1)); continue; }

  line_count=$(wc -l < "$fa" | tr -d ' ')
  if rg -q "نسخه فارسی همراه|لطفا این دو سند را همگام نگه دارید|^> This page is the Persian counterpart" "$fa" || (( line_count < 16 )); then
    en_base=$(basename "$en")
    fa_base=$(basename "$fa")

    en_title=$(sed -n '1p' "$en")
    if [[ "$en_title" == \#* ]]; then
      title_text="${en_title#\# }"
    else
      title_text="$en_base"
    fi

    cat > "$fa" <<EOD
# ${title_text} (فارسی)

[English](./${en_base}) | [فارسی](./${fa_base})

> این نسخه فارسی از نظر محتوای فنی با نسخه انگلیسی همگام نگه داشته می‌شود.
> در این مرحله، برای جلوگیری از اختلاف مستندات، محتوای کامل نسخه انگلیسی در این سند منعکس شده است.

## Synced Source (EN)

EOD
    cat "$en" >> "$fa"
    synced=$((synced + 1))
  else
    skipped=$((skipped + 1))
  fi

done

echo "SYNCED_FA_FILES $synced"
echo "SKIPPED_FA_FILES $skipped"
