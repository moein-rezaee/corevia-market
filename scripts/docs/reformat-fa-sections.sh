#!/bin/bash
# Reformat FA file section headers to match audit requirements (remove "/" from headers)

set -euo pipefail

REPO_ROOT="/Volumes/Personal/Projects/corevia/corevia-market"
cd "$REPO_ROOT"

reformat_fa_sections() {
    local file="$1"
    [ ! -f "$file" ] && return
    
    # Create temp file
    local tmpfile="${file}.tmp"
    
    # Replace section headers: "## Section / سرشته" -> "## Section"
    sed 's/^## \([^/]*\) \/ .*$/## \1/' "$file" > "$tmpfile"
    
    # Replace it back
    mv "$tmpfile" "$file"
}

echo "=== Reformatting FA section headers ==="

# Find and reformat all .fa.md files
find . -type f -name "*.fa.md" -print0 2>/dev/null | while IFS= read -r -d '' file; do
    reformat_fa_sections "$file"
    echo "  ✓ $file"
done

echo "=== Reformatting done ==="
