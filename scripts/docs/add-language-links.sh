#!/bin/bash
# Add reciprocal language links to all spec files (changelog, contracts, etc)

set -euo pipefail

REPO_ROOT="/Volumes/Personal/Projects/corevia/corevia-market"
cd "$REPO_ROOT"

add_language_link() {
    local file="$1"
    local is_fa="$2"  # "yes" if .fa.md file
    
    if [ ! -f "$file" ]; then
        return
    fi
    
    local content=$(cat "$file" | head -1)
    
    # Check if first line already has language link
    if echo "$content" | grep -qE '^\[English\]|^\[فارسی\]'; then
        return  # Already has link
    fi
    
    # Determine sibling file name
    local base="${file%.fa.md}"
    base="${base%.md}"
    
    if [ "$is_fa" = "yes" ]; then
        # This is .fa.md file, link should point to .md
        local sibling="${base}.md"
        local link="[English]($(basename "$sibling"))"
    else
        # This is .md file, link should point to .fa.md
        local sibling="${base}.fa.md"
        local link="[فارسی]($(basename "$sibling"))"
    fi
    
    # Add link at the very top
    if [ -f "$sibling" ]; then
        {
            echo "$link"
            cat "$file"
        } > "$file.tmp"
        mv "$file.tmp" "$file"
        echo "  ✓ Added link to: $file"
    fi
}

echo "=== Adding reciprocal language links to spec files ==="

# Find all changelog.md and changelog.fa.md files
echo "Processing changelog files..."
find . -path "*/docs/specs/changelog.md" -o -path "*/docs/specs/changelog.fa.md" 2>/dev/null | while read -r file; do
    if [ -f "$file" ]; then
        is_fa="no"
        [[ "$file" == *.fa.md ]] && is_fa="yes"
        add_language_link "$file" "$is_fa"
    fi
done

# Find all contracts.md and contracts.fa.md files
echo "Processing contracts files..."
find . -path "*/docs/specs/contracts.md" -o -path "*/docs/specs/contracts.fa.md" 2>/dev/null | while read -r file; do
    if [ -f "$file" ]; then
        is_fa="no"
        [[ "$file" == *.fa.md ]] && is_fa="yes"
        add_language_link "$file" "$is_fa"
    fi
done

# Find all overview.md and overview.fa.md files
echo "Processing overview files..."
find . -path "*/docs/specs/overview.md" -o -path "*/docs/specs/overview.fa.md" 2>/dev/null | while read -r file; do
    if [ -f "$file" ]; then
        is_fa="no"
        [[ "$file" == *.fa.md ]] && is_fa="yes"
        add_language_link "$file" "$is_fa"
    fi
done

echo "=== Language link addition complete ==="
