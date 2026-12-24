#!/bin/bash
# ════════════════════════════════════════════════════════════════
# Setup Git Hooks for Version & Documentation Enforcement
# ════════════════════════════════════════════════════════════════
#
# This script installs pre-commit hooks that enforce:
# - Version bump on code changes
# - Documentation updates on code changes
# - Bilingual pair validation
#
# Usage: bash scripts/setup-git-hooks.sh
#
# ════════════════════════════════════════════════════════════════

set -e

echo "Setting up git hooks..."

HOOKS_DIR="scripts/git-hooks"
GIT_HOOKS_DIR=".git/hooks"

if [ ! -d "$GIT_HOOKS_DIR" ]; then
  echo "Error: Not in a git repository!"
  exit 1
fi

# Copy pre-commit hook
echo "Installing pre-commit hook..."
cp "$HOOKS_DIR/pre-commit" "$GIT_HOOKS_DIR/pre-commit"
chmod +x "$GIT_HOOKS_DIR/pre-commit"
echo "✓ pre-commit hook installed"

# Create prepare-commit-msg hook for template
cat > "$GIT_HOOKS_DIR/prepare-commit-msg" << 'EOF'
#!/bin/bash
# Auto-add commit message template if needed
COMMIT_MSG_FILE=$1
if [ ! -s "$COMMIT_MSG_FILE" ]; then
  cat > "$COMMIT_MSG_FILE" << 'TEMPLATE'
# [type]: [subject]
# Examples: docs: Update API, feat: Add version bump check, fix: Doc link

# [body]
# Explain WHAT and WHY, not HOW

# [footer]
# Closes: #123
# Breaking Change: (if any)
TEMPLATE
fi
EOF
chmod +x "$GIT_HOOKS_DIR/prepare-commit-msg"
echo "✓ prepare-commit-msg hook installed"

echo ""
echo "╔════════════════════════════════════════════════════════╗"
echo "║  Git Hooks Setup Complete!                             ║"
echo "╚════════════════════════════════════════════════════════╝"
echo ""
echo "Installed hooks:"
echo "  • pre-commit: Enforces version bump & doc updates"
echo "  • prepare-commit-msg: Provides commit template"
echo ""
echo "Git hooks are now active for this repository!"
