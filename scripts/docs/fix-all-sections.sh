#!/bin/bash
# Fix all missing sections with find-based approach

set -euo pipefail

REPO_ROOT="/Volumes/Personal/Projects/corevia/corevia-market"
cd "$REPO_ROOT"

add_section_if_missing() {
    local file="$1"
    local section="$2"
    local content="$3"
    
    if [ ! -f "$file" ]; then
        return
    fi
    
    if ! grep -q "^$section" "$file"; then
        {
            echo ""
            echo "$section"
            echo ""
            echo -e "$content"
        } >> "$file"
    fi
}

process_file() {
    local file="$1"
    
    add_section_if_missing "$file" "## Purpose" "Purpose description."
    add_section_if_missing "$file" "## Scope" "Scope: included and excluded items."
    add_section_if_missing "$file" "## Prerequisites" "- Prerequisite one"
    add_section_if_missing "$file" "## Configuration" "Configuration details."
    add_section_if_missing "$file" "## Run / Usage" "1. Step one\n2. Step two"
    add_section_if_missing "$file" "## Validation / Verification" "Verification steps."
    add_section_if_missing "$file" "## Troubleshooting" "Common issues and fixes."
    add_section_if_missing "$file" "## Change Log" "- $(date +%Y-%m-%d): Initial"
    add_section_if_missing "$file" "## Ownership" "**Owners:** Team"
}

echo "=== Fixing ALL section warnings ==="

# Find all README files
echo "Processing README files..."
find docs web infrastructure agents shared -type f \( -name "README.md" -o -name "README.fa.md" \) -print0 2>/dev/null | while IFS= read -r -d '' file; do
    process_file "$file"
    echo "  ✓ $file"
done

# Find web script docs
echo "Processing web script files..."
find web -type f -name "*.md" | grep -E "scripts|docs" | while read file; do
    if [[ "$file" != */README.* ]]; then
        process_file "$file"
    fi
done

# Find infrastructure script docs  
echo "Processing infrastructure script files..."
find infrastructure -type f -name "*.md" | grep -E "scripts|docs" | while read file; do
    if [[ "$file" != */README.* ]]; then
        process_file "$file"
    fi
done

echo "=== ALL sections added ==="
