# 🤖 Scripts Development Guide for AI Agents

This document provides guidelines for AI agents (like Claude Code) when creating or modifying automation scripts in this repository.

## 📋 Core Principles

### 1. Directory Structure

Each script **MUST** follow this structure:

```
scripts/
├── AGENT.md                    # This file (agent guidelines)
├── README.md                   # User-facing documentation
└── script-name/
    ├── script-name.sh          # Main executable script
    ├── README.md               # Script-specific documentation
    └── prerequisites/          # Optional: dependency scripts
        └── other-scripts/      # Symlinks or references to dependencies
```

### 2. Language Requirements

- ✅ **English ONLY** in all script code, comments, and output
- ✅ **No Persian text** in scripts (Persian is allowed in user documentation)
- ✅ Variable names, function names, and comments must be in English
- ✅ User-facing messages and prompts must be in English

### 3. Documentation Standards

#### Each script folder MUST contain:

1. **Main script file** (`script-name.sh`)
   - Must be executable (`chmod +x`)
   - Must have shebang: `#!/bin/bash`
   - Must include header comment block

2. **README.md** with these sections:
   - Title and brief description
   - Prerequisites (dependencies, tools, system requirements)
   - Quick Start (simple usage examples)
   - Options/Flags (table format)
   - Environment Variables (table format)
   - Examples (real-world usage scenarios)
   - Output/Return format
   - License

3. **Prerequisites Section**
   - List all dependency scripts
   - List all external tools required
   - Include installation commands

### 4. Dependency Management

#### How to declare dependencies:

```markdown
## Prerequisites

### Script Dependencies

- [otp-reader](./otp-reader/) - Read OTP codes from Redis
- [verify-user](./verify-user/) - User authentication flow

### External Tools

- curl
- jq
- Python 3.6+
- Docker (if applicable)
```

#### How to reference dependencies in code:

```bash
# Load dependency script
SCRIPT_DIR="$(cd "$(dirname "$0")" && pwd)"
PARENT_DIR="$(dirname "$SCRIPT_DIR")"
source "$PARENT_DIR/common-utils/helpers.sh"  # If using shared utilities
```

### 5. Standard Flags

All scripts SHOULD support these common flags:

- `-h, --help` - Show help message
- `-v, --verbose` - Enable verbose output
- `-d, --dry-run` - Show what would happen without executing
- `-s, --server` - Override default server address
- `-y, --yes` - Non-interactive mode (answer yes to all prompts)

### 6. Configuration Defaults

Default server configuration (can be overridden):

```bash
SERVER="${SERVER:-198.51.100.155}"
SSH_USER="${SSH_USER:-ubuntu}"
SSH_KEY="${SSH_KEY:-~/.ssh/ar-online-shop-privatekey.pem}"
REGISTRY="${REGISTRY:-nexus.example.invalid:8083}"

# Service ports
IDENTITY_PORT="5270"
OTP_PORT="5254"
NOTIFICATION_PORT="5260"
CUSTOMER_PORT="5265"
CATALOG_PORT="5267"
BASKET_PORT="5269"
ORDER_PORT="5271"
INVOICE_PORT="5272"
PAYMENT_PORT="5273"
GATEWAY_PORT="5280"
SEPIDAR_GATEWAY_PORT="5090"
```

### 7. Error Handling

Scripts MUST include proper error handling:

```bash
set -e  # Exit on error
set -o pipefail  # Catch errors in pipes

# Custom error handler
error_exit() {
    echo "❌ Error: $1" >&2
    exit 1
}

# Usage
command || error_exit "Failed to execute command"
```

### 8. Output Formatting

Use consistent formatting:

```bash
# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m'

# Emojis for visual feedback
ROCKET="🚀"
CHECK="✅"
CROSS="❌"
WARN="⚠️"
INFO="ℹ️"

# Example usage
echo -e "${GREEN}${CHECK} Success${NC}"
echo -e "${RED}${CROSS} Failed${NC}"
echo -e "${YELLOW}${WARN} Warning${NC}"
```

### 9. Version Extraction

For scripts that need service versions:

```bash
# Extract version from .env file
get_version() {
    local service_name="$1"
    local env_file="$2"

    if [[ -f "$env_file" ]]; then
        grep "^${service_name}_APP_VERSION=" "$env_file" | cut -d'=' -f2 | tr -d '"' | tr -d "'"
    else
        echo "latest"
    fi
}

# Example usage
VERSION=$(get_version "CATALOG" "./CatalogService/CatalogService.Api/.env")
```

### 10. Service Discovery

Standard service definitions:

```bash
# Service metadata array (name:port:dockerfile:env)
declare -A SERVICES=(
    ["identity-service"]="5270:IdentityService/IdentityService.Api/Dockerfile:IdentityService/IdentityService.Api/.env"
    ["catalog-service"]="5267:CatalogService/CatalogService.Api/Dockerfile:CatalogService/CatalogService.Api/.env"
    ["basket-service"]="5269:BasketService/BasketService.Api/Dockerfile:BasketService/BasketService.Api/.env"
    ["order-service"]="5271:OrderService/OrderService.Api/Dockerfile:OrderService/OrderService.Api/.env"
    # ... add all services
)

# Parse service info
parse_service() {
    local service_key="$1"
    local service_data="${SERVICES[$service_key]}"

    IFS=':' read -r port dockerfile env <<< "$service_data"
    echo "Port: $port, Dockerfile: $dockerfile, Env: $env"
}
```

## 🔗 Dependency Chain Reference

Current dependency hierarchy:

```
docker-build (standalone)
│
otp-reader (base script)
└─→ verify-user
    └─→ device-register
        └─→ refresh-token
```

## 📦 Creating a New Script

### Checklist for AI Agents:

1. ✅ Create script directory: `scripts/new-script/`
2. ✅ Create main script: `scripts/new-script/new-script.sh`
3. ✅ Add shebang and header comment
4. ✅ Include standard flags: `-h`, `-v`, `-d`, `-s`, `-y`
5. ✅ Add error handling with `set -e` and `set -o pipefail`
6. ✅ Use English-only for all code and output
7. ✅ Create comprehensive `README.md`
8. ✅ Document all prerequisites and dependencies
9. ✅ Add usage examples (minimum 3)
10. ✅ Update main `scripts/README.md` with new script entry
11. ✅ Update dependency chain diagram if applicable
12. ✅ Make script executable: `chmod +x new-script.sh`
13. ✅ Test script with `--dry-run` mode
14. ✅ Test script with actual execution
15. ✅ Verify no Persian text exists in script

## 🚨 Common Mistakes to Avoid

- ❌ Using Persian text in scripts
- ❌ Hardcoding server credentials in script files
- ❌ Not including error handling
- ❌ Missing README.md documentation
- ❌ Not declaring dependencies
- ❌ Forgetting to make script executable
- ❌ Not supporting `--dry-run` mode
- ❌ Missing help (`-h`) flag
- ❌ Not following naming conventions

## 🔍 Code Review Checklist

Before finalizing any script, verify:

- [ ] All text is in English (no Persian)
- [ ] README.md exists and is complete
- [ ] Dependencies are clearly documented
- [ ] Standard flags are supported
- [ ] Error handling is present
- [ ] Script is executable
- [ ] Examples are provided
- [ ] Server defaults are configurable
- [ ] Dry-run mode works correctly
- [ ] Help message is informative
- [ ] Output is well-formatted with emojis
- [ ] Main scripts/README.md is updated

## 📖 Template Structure

### Minimal Script Template:

```bash
#!/bin/bash
# ╔═══════════════════════════════════════════════════════════════╗
# ║                      Script Name                              ║
# ║                                                               ║
# ║  Brief description of what this script does                  ║
# ║  Usage: ./script-name.sh [options] [arguments]               ║
# ╚═══════════════════════════════════════════════════════════════╝

set -e
set -o pipefail

# Configuration defaults
SERVER="${SERVER:-198.51.100.155}"
VERBOSE=false

# Colors and emojis
GREEN='\033[0;32m'
RED='\033[0;31m'
NC='\033[0m'
CHECK="✅"
CROSS="❌"

# Functions
show_help() {
    cat << EOF
Usage: ./script-name.sh [options] [arguments]

Brief description

Options:
  -h, --help      Show this help message
  -v, --verbose   Enable verbose output
  -s, --server    Server address (default: $SERVER)

Examples:
  ./script-name.sh
  ./script-name.sh -v
  ./script-name.sh -s custom-server.com
EOF
}

error_exit() {
    echo -e "${RED}${CROSS} Error: $1${NC}" >&2
    exit 1
}

# Parse arguments
while [[ $# -gt 0 ]]; do
    case $1 in
        -h|--help) show_help; exit 0 ;;
        -v|--verbose) VERBOSE=true; shift ;;
        -s|--server) SERVER="$2"; shift 2 ;;
        *) echo "Unknown option: $1"; show_help; exit 1 ;;
    esac
done

# Main logic
main() {
    echo -e "${GREEN}${CHECK} Script execution started${NC}"
    # Your code here
}

main
```

## 🎯 Special Script Types

### Deployment Scripts

For deployment scripts (like the requested `docker-deploy`):

- Must read current `docker-compose.yml` state
- Must support selective service deployment
- Must handle service stop → image cleanup → pull → start flow
- Must preserve data volumes
- Must support rollback capability
- Must log all actions

### Build Scripts

For build scripts (like existing `docker-build`):

- Must read version from service `.env` files
- Must support multi-platform builds
- Must tag images correctly
- Must support registry push
- Must show build summary

## 📜 License

All scripts must include MIT License reference.

---

**Last Updated:** 2025-12-21
**Maintained By:** OnlineShop Development Team

<!-- SPEC_DRIVEN_BASELINE_2026_02_17 -->

## Spec-Driven Workflow (Baseline)

- Source of truth for specs:
  - Global and cross-service rules: `docs/specs/`
  - Service-specific specs: `<Service>/docs/specs/`
  - Frontend behavior/contracts: `../corevia-nikplus-ui/docs/specs/`
- Minimum required spec artifacts for each feature/change:
  - `overview.md` (business goal + scope)
  - `contracts.md` (HTTP/API payloads, status codes, errors)
  - `acceptance.md` (testable scenarios)
  - Optional: `changelog.md` for versioned contract changes
- Delivery rule:
  - No implementation PR is complete unless related specs are created/updated in the same change.
  - Agents must read related specs before editing code and must update specs when behavior changes.
- Agent role vs spec role:
  - AGENT files define execution behavior and coding guardrails.
  - Specs define product/API behavior contracts.
  - Agents do not replace specs; they execute according to specs.
- Runtime validation expectation:
  - For any endpoint/flow change, verify implementation, tests, and docs against `contracts.md` and `acceptance.md`.

<!-- CHANGE_GOVERNANCE_BASELINE_2026_02_17 -->

## Change Governance (Mandatory)

- For every behavior/config/deployment change, evaluate version impact and bump versions when needed.
- Version bump policy:
  - Main environment files (real/main env, not example-only) must be updated when runtime behavior or deployment artifact changes.
  - Project file version metadata must be updated when release/version tracking requires it.
  - Environment version keys and project version values must stay synchronized.
- Spec-driven update policy:
  - If change affects behavior/contract/validation/error handling, update related specs in the same change.
  - If change affects implementation workflow/rules, update relevant AGENTS docs in the same change.
- Architecture and quality policy:
  - Keep implementation aligned with Clean Code principles.
  - Preserve Clean Architecture boundaries.
  - Support CQRS and Vertical Slice patterns simultaneously in service design.
  - Do not introduce changes that couple layers in a way that breaks these patterns.
