[فارسی](./README.fa.md)

# AI & Agent Documentation

Last Updated: 2026-04-12
Owner: Platform Engineering
Status: Active
Version: 1.0.0

## Purpose
This directory contains documentation and guidance for AI agents, LLMs, and automated tooling working with the OnlineShop codebase.

## Scope
- Agent behavior rules and policies
- Documentation structure for AI readability
- Code patterns favorable to AI understanding
- Integration with AI-powered development tools
- Prompt engineering for this codebase
- Validation and guardrails for AI-generated code

## Prerequisites
- Understanding of the project structure
- Familiarity with AGENTS.md files
- Knowledge of AI capabilities and limitations
- Experience with code review and quality gates

## Contents

### Agent Configuration
- [AGENTS_OVERVIEW.md](./AGENTS_OVERVIEW.md) - Overview of active agents in the project
- [DOC_AGENT_RULES.md](./DOC_AGENT_RULES.md) - Rules for documentation auto-update agent
- [CODE_AGENT_RULES.md](./CODE_AGENT_RULES.md) - Rules for code generation agents
- [AGENT_CUSTOMIZATION.md](./AGENT_CUSTOMIZATION.md) - How to customize agent behavior

### AI-Friendly Documentation
- [DOCUMENTATION_FOR_AI.md](./DOCUMENTATION_FOR_AI.md) - How to structure docs for AI understanding
- [CODE_PATTERNS_FOR_AI.md](./CODE_PATTERNS_FOR_AI.md) - Code patterns that AI learns from
- [AMBIGUITY_RESOLUTION.md](./AMBIGUITY_RESOLUTION.md) - Removing ambiguity in specs

### Prompt Engineering
- [PROMPT_LIBRARY.md](./PROMPT_LIBRARY.md) - Effective prompts for this codebase
- [DOMAIN_CONTEXT.md](./DOMAIN_CONTEXT.md) - Domain knowledge snippets for prompts
- [BOUNDED_CONTEXTS.md](./BOUNDED_CONTEXTS.md) - Service boundaries for AI understanding

### Quality & Validation
- [AI_GENERATED_CODE_CHECKLIST.md](./AI_GENERATED_CODE_CHECKLIST.md) - Code review checklist for AI output
- [AGENT_FAILURE_MODES.md](./AGENT_FAILURE_MODES.md) - Common agent mistakes and how to prevent them
- [VALIDATION_RULES.md](./VALIDATION_RULES.md) - Automated validation for AI changes

## Configuration
- `docs/.instructions.md` - Global instructions for all agents
- `<Service>/AGENTS.md` - Service-specific agent rules
- `scripts/ai/` - AI-related scripts and utilities
- CI/CD pipeline validation stage for AI changes

## Run / Usage

### For AI agents:
1. Read `docs/.instructions.md` for global rules
2. Read `<Service>/AGENTS.md` for service-specific rules
3. Consult [DOCUMENTATION_FOR_AI.md](./DOCUMENTATION_FOR_AI.md) when reading project docs
4. Refer to [PROMPT_LIBRARY.md](./PROMPT_LIBRARY.md) for effective patterns

### For developers guiding AI:
1. Read [AGENT_CUSTOMIZATION.md](./AGENT_CUSTOMIZATION.md) to fine-tune agent behavior
2. Use [PROMPT_LIBRARY.md](./PROMPT_LIBRARY.md) for effective prompting
3. Review [AI_GENERATED_CODE_CHECKLIST.md](./AI_GENERATED_CODE_CHECKLIST.md) before merging
4. Report agent failures to [AGENT_FAILURE_MODES.md](./AGENT_FAILURE_MODES.md)

### For code review:
1. Check AI-generated code against [AI_GENERATED_CODE_CHECKLIST.md](./AI_GENERATED_CODE_CHECKLIST.md)
2. Validate with [VALIDATION_RULES.md](./VALIDATION_RULES.md)
3. Ensure updated docs per [DOCUMENTATION_FOR_AI.md](./DOCUMENTATION_FOR_AI.md)

## Validation / Verification
- Agent rule conflicts checked in CI/CD
- AI-generated code passes all normal linting and tests
- Documentation updated with each code change
- No ambiguous specs or orphan docs
- Validation: `scripts/ai/validate.sh` (if available)

## Troubleshooting
- **Agent making wrong decisions?** Check [AGENT_FAILURE_MODES.md](./AGENT_FAILURE_MODES.md)
- **Agent not finding the right docs?** Improve [DOCUMENTATION_FOR_AI.md](./DOCUMENTATION_FOR_AI.md)
- **Agent-generated code failing tests?** Review [AI_GENERATED_CODE_CHECKLIST.md](./AI_GENERATED_CODE_CHECKLIST.md)
- **Ambiguous requirements confusing agent?** Simplify using [AMBIGUITY_RESOLUTION.md](./AMBIGUITY_RESOLUTION.md)

## Change Log
- 2026-04-12: AI documentation directory created with placeholder structure

## Ownership
- Platform Engineering
- AI / ML Team (if applicable)
- Code Quality & DevOps
