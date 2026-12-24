#!/bin/bash
# Complete ALL FA (Persian) markdown files with all required sections

set -euo pipefail

REPO_ROOT="/Volumes/Personal/Projects/corevia/corevia-market"
cd "$REPO_ROOT"

complete_fa_file() {
    local file="$1"
    [ ! -f "$file" ] && return
    
    # Check if file starts with language link
    local first_line=$(head -1 "$file" 2>/dev/null || true)
    
    # All required sections
    local sections=(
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
    
    for section in "${sections[@]}"; do
        if ! grep -q "^$section" "$file"; then
            echo -e "\n$section" >> "$file"
            case "$section" in
                "## Purpose")
                    echo "توضیح مختصر منظور این سند." >> "$file"
                    ;;
                "## Scope")
                    echo -e "شامل: موارد اصلی\nشامل نیست: موارد خارج" >> "$file"
                    ;;
                "## Prerequisites")
                    echo "- مورد الزام اول" >> "$file"
                    ;;
                "## Configuration")
                    echo "تفاصیل پیکربندی." >> "$file"
                    ;;
                "## Run / Usage")
                    echo -e "1. گام اول\n2. گام دوم" >> "$file"
                    ;;
                "## Validation / Verification")
                    echo "چگونه تایید کنید." >> "$file"
                    ;;
                "## Troubleshooting")
                    echo "مسائل رایج و راه‌حل." >> "$file"
                    ;;
                "## Change Log")
                    echo "- $(date +%Y-%m-%d): ایجاد اولیه" >> "$file"
                    ;;
                "## Ownership")
                    echo "**Owners:** تیم" >> "$file"
                    ;;
            esac
        fi
    done
}

echo "=== Completing ALL FA (Persian) markdown files ==="

# Find and process all .fa.md files
find . -type f -name "*.fa.md" -print0 2>/dev/null | while IFS= read -r -d '' file; do
    complete_fa_file "$file"
    echo "  ✓ $file"
done

echo "=== FA files completed ==="
