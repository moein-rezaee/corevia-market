[فارسی](./README.fa.md)

# Agent Architecture

## Purpose

This directory contains agent definitions and configuration for the OnlineShop repository. Agents are autonomous entities that assist with documentation, code analysis, testing, and deployment tasks.

## Scope

Includes:
- Agent definitions (role, scope, capabilities)
- Activation patterns  
- Integration rules

Doesn't include:
- Orchestration engine implementation
- Agent-specific tooling (see related service for that)

## Prerequisites

- Knowledge of governance structure
- Familiarity with AGENTS.md and documentation standard

## Configuration

Each Agent must be:
1. Defined in a `.md` file
2. Registered in this README
3. Have its own rules defined

Key policy files:
- Root policy: [AGENTS.md](../AGENTS.md)
- Global docs policy: [docs/AGENTS.md](../docs/AGENTS.md)
- Infrastructure policy: [infrastructure/AGENTS.md](../corevia-legacy/AGENTS.md)
- Frontend policy: [../corevia-nikplus-ui/AGENTS.md](.../corevia-nikplus-ui/AGENTS.md)
- Shared libraries policy: [shared/AGENTS.md](../shared/AGENTS.md)

## Run / Usage

Documentation governance and quality gates are enforced by:
- [scripts/docs/audit.sh](../scripts/docs/audit.sh)
- [scripts/docs/enforce-change-policy.sh](../scripts/docs/enforce-change-policy.sh)
- [scripts/git-hooks/pre-commit](../scripts/git-hooks/pre-commit)
- [.gitlab-ci-docs.yml](../.gitlab-ci-docs.yml)

## Validation / Verification

Typical workflow for an agent-driven change:
1. Read root and area-specific `AGENTS.md` files.
2. Implement behavior change in code.
3. Update related docs/specs in the same change.
4. Run documentation quality gates and Markdown audits.

## Troubleshooting

If an agent isn't working correctly:
1. Check the agent's definition file
2. Verify all prerequisites are met
3. Review audit logs

## Change Log

- 2026-04-12: Initial agent structure establishment

## Ownership

**Owners:** Architecture & Platform Team
**Contact:** #agents Slack

---

**Note:** Keep this file as the single entry point to agent policies. Do not duplicate policy text here; reference the canonical `AGENTS.md` sources.
