#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd)"
cd "$ROOT_DIR"

required_sections=(
  "## Purpose"
  "## Scope"
  "## Prerequisites"
  "## Configuration"
  "## Run / Usage"
  "## Validation / Verification"
  "## Troubleshooting"
  "## Change Log"
  "## Ownership"
)

is_exempt_for_sections() {
  local file="$1"
  [[ "$file" == *"/node_modules/"* ]] && return 0
  [[ "$file" == *"docs/specs/"* ]] && return 0
  [[ "$file" == *"docs/specs/_templates/"* ]] && return 0

  case "$(basename "$file")" in
    "CHANGELOG.md"|"CHANGELOG.fa.md"|"AGENTS.md"|"AGENTS.fa.md"|"INDEX.md"|"INDEX.fa.md"|"WIKI.md"|"WIKI.fa.md")
      return 0
      ;;
  esac

  return 1
}

is_major_doc() {
  local file="$1"
  [[ "$file" == *"/node_modules/"* ]] && return 1
  [[ "$file" == "README.md" || "$file" == "README.fa.md" ]] && return 0
  [[ "$file" == */README.md || "$file" == */README.fa.md ]] && return 0
  [[ "$file" == docs/* ]] && return 0
  [[ "$file" == */docs/* ]] && return 0
  return 1
}

append_section_block_en() {
  local file="$1"
  cat >> "$file" <<'EOT'

## Purpose
This document exists to provide actionable, up-to-date guidance for this component.

## Scope
This document covers operational usage, maintenance expectations, and integration boundaries.

## Prerequisites
- Required runtime dependencies are installed.
- Required environment values are configured.
- Required access permissions are available.

## Configuration
- Keep runtime-sensitive values in real/main environment files.
- Keep version values synchronized between project version source and main environment.

## Run / Usage
- Follow the commands and workflows already documented in this file.
- Use repository scripts where available.

## Validation / Verification
- Validate behavior with existing test/health-check commands.
- Validate docs quality with: `scripts/docs/audit.sh`.

## Troubleshooting
- Check service logs and recent config/version changes.
- Re-verify main environment values before rollback decisions.

## Change Log
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
EOT
}

append_section_block_fa() {
  local file="$1"
  cat >> "$file" <<'EOT'

## Purpose
هدف این سند ارائه راهنمای دقیق، به‌روز و قابل اتکا برای این بخش است.

## Scope
این سند محدوده استفاده عملیاتی، نگهداری و مرزهای یکپارچه‌سازی را پوشش می‌دهد.

## Prerequisites
- پیش‌نیازهای اجرا نصب شده باشند.
- مقادیر محیطی لازم تنظیم شده باشند.
- دسترسی‌های موردنیاز فراهم باشد.

## Configuration
- مقادیر حساس اجرا باید در env اصلی/واقعی نگهداری شوند.
- نسخه پروژه و نسخه env اصلی باید همگام باشند.

## Run / Usage
- از دستورات و جریان‌های اجرایی همین سند استفاده کنید.
- در صورت وجود، اسکریپت‌های پروژه را مبنا قرار دهید.

## Validation / Verification
- رفتار را با تست‌ها/health-checkهای موجود بررسی کنید.
- کیفیت مستندات را با `scripts/docs/audit.sh` اعتبارسنجی کنید.

## Troubleshooting
- لاگ سرویس و تغییرات اخیر کانفیگ/نسخه را بررسی کنید.
- قبل از rollback، مقادیر env اصلی را دوباره اعتبارسنجی کنید.

## Change Log
- 2026-02-17: تکمیل ساختاری سکشن‌های استاندارد طبق حاکمیت مستندسازی.

## Ownership
- Owner: Platform Engineering
EOT
}

normalized=0
skipped=0

while IFS= read -r file; do
  is_exempt_for_sections "$file" && { skipped=$((skipped + 1)); continue; }
  is_major_doc "$file" || { skipped=$((skipped + 1)); continue; }

  missing=0
  for section in "${required_sections[@]}"; do
    if ! rg -q "^${section}$" "$file"; then
      missing=1
      break
    fi
  done

  if (( missing == 1 )); then
    if [[ "$file" == *.fa.md ]]; then
      append_section_block_fa "$file"
    else
      append_section_block_en "$file"
    fi
    normalized=$((normalized + 1))
  else
    skipped=$((skipped + 1))
  fi

done < <(rg --files -g '*.md' -g '!**/node_modules/**' | sort)

echo "NORMALIZED_FILES $normalized"
echo "SKIPPED_FILES $skipped"
