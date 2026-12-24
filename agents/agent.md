[فارسی](./agent.fa.md)

# Agent Architecture

## Overview

This directory contains agent definitions and configuration for the OnlineShop repository. Agents are autonomous entities that assist with documentation, code analysis, testing, and deployment tasks.

## Agents

### Documentation Agent
- **File:** `doc-agent.md`
- **Purpose:** Maintain, audit, and evolve the documentation system
- **Scope:** All documentation files, specs, and guides
- **Capabilities:**
  - Full repository audit (links, pairing, sections, placeholders)
  - Documentation writing and rewriting
  - Bilingual (EN/FA) content synchronization
  - Changelog and spec generation
  - Change governance validation

### Code Analysis Agent
- **Scope:** Source code structure and architecture
- **Capabilities:**
  - Service dependency analysis
  - Code quality assessment
  - Module documentation mapping

## How Agents Work

1. **Activation:** Agents are triggered by specific patterns or explicit human requests
2. **Scope:** Each agent has a defined scope of responsibility
3. **Safety:** Non-breaking changes only; documentation focus
4. **Reporting:** All changes are committed with clear messages

## Agent Interaction Rules

- Agents MUST follow AGENTS.md rules at root and service levels
- Agents MUST validate changes against audit.sh before committing
- Agents MUST maintain bilingual pairing (EN/FA)
- Agents MUST update version files when making behavioral changes
- Agents MUST document all changes in spec files

### WooCommerce Destructive-Action Rule

- Agents MUST NEVER delete, trash, permanently remove, bulk-delete, or otherwise destroy WooCommerce data using WooCommerce API keys/secrets or any API in any scenario.
- This covers orders, products, customers, webhooks, media, metadata, tests, scripts, diagnostics, retries, cleanup, and migrations.
- Execution requires disclosure of exact targets, scope, command, side effects, reversibility, and rollback plan, followed by explicit affirmative user approval for that exact operation immediately before execution.

## Extension & Customization

To create a new agent:

1. Create `{agent-name}-agent.md` in this directory
2. Define scope, activation patterns, and capabilities
3. Register in this file
4. Add validation rules to root AGENTS.md if needed

## Related Documentation

- [Root AGENTS.md](../AGENTS.md) - Global governance rules
- [Documentation Standard](../docs/standards/DOCUMENTATION_STANDARD.md) - Content standards
- [Audit Script](../scripts/docs/audit.sh) - Validation tooling
- [Change Policy](../scripts/docs/enforce-change-policy.sh) - Version/docs/spec coupling
