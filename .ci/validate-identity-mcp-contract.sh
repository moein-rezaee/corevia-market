#!/usr/bin/env bash
set -euo pipefail

MARKET_ROOT="${CI_PROJECT_DIR:-$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)}"
STANDARDS_ROOT="${COREVIA_STANDARDS_ROOT:-${MARKET_ROOT}/../corevia-standards}"
RUNNER="${STANDARDS_ROOT}/bin/corevia-run"

if [[ ! -x "${RUNNER}" ]]; then
  echo "Corevia Standards runner is unavailable: ${RUNNER}" >&2
  echo "Set COREVIA_STANDARDS_ROOT to the pinned standards checkout; parity validation is fail-closed." >&2
  exit 1
fi

run_pattern() {
  local pattern="$1"
  local values="$2"
  echo "VALIDATE ${pattern} ${values}"
  ruby "${RUNNER}" validate --pattern "${pattern}" --values "${MARKET_ROOT}/${values}"
}

run_pattern mcp-service.create-or-migrate .corevia/operations/identity-service-mcp-create-or-migrate.values.yaml
run_pattern mcp-contract.validate .corevia/operations/identity-service-mcp-contract.values.yaml
run_pattern mcp-permission-parity.validate .corevia/operations/identity-service-mcp-parity.values.yaml
run_pattern mcp-source.create-or-update .corevia/operations/identity-service-mcp-source.values.yaml
run_pattern mcp-source.migrate-or-adopt .corevia/operations/identity-service-mcp-migrate-or-adopt.values.yaml

echo "Identity MCP Standard contract, parity, and lifecycle validation passed."
