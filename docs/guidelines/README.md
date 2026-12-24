[فارسی](./README.fa.md)

# Engineering Guidelines

Last Updated: 2026-04-12
Owner: Platform Engineering
Status: Active
Version: 1.0.0

## Purpose
This directory contains coding, documentation, and operational guidelines for the OnlineShop project.

## Scope
- Code style and architecture guidelines
- Documentation standards (primary reference: DOCUMENTATION_STANDARD.md)
- Git workflow and branching strategy
- PR review checklist
- Testing and quality expectations
- Deployment and operational procedures

## Prerequisites
- Familiarity with the project structure
- Understanding of C#, TypeScript, and Docker
- Access to shared tools (GitLab, Jira, Slack)

## Contents

### Documentation
- [DOCUMENTATION_STANDARD.md](../standards/DOCUMENTATION_STANDARD.md) **(MANDATORY)** - Master documentation rules
- STYLE_GUIDE.md - Writing style and tone for technical docs
- TEMPLATE_USAGE.md - How to use doc templates

### Code Quality
- CODE_STYLE.md - Language-specific coding conventions
- ARCHITECTURE_PRINCIPLES.md - Clean Architecture, CQRS, Vertical Slice patterns
- TESTING_STANDARDS.md - Unit, integration, and E2E testing expectations
- SECURITY_GUIDELINES.md - Authentication, authorization, and data protection

### Git & Workflow
- GIT_WORKFLOW.md - Branching strategy (GitFlow/trunk-based)
- PR_STANDARDS.md - Pull request checklist and review guidelines
- COMMIT_MESSAGE_STANDARDS.md - Commit message format and conventions
- MERGE_STRATEGY.md - When to squash, rebase, or merge

### Operations
- DEPLOYMENT_CHECKLIST.md - Production deployment procedures
- INCIDENT_RESPONSE.md - How to handle outages and issues
- MONITORING.md - Logging, metrics, and alerting standards
- SCALING_GUIDE.md - Horizontal scaling and performance tuning

### Development Setup
- See [../setup/](../setup/) for local development guides

## Configuration
- All guidelines reference DOCUMENTATION_STANDARD.md as the master source
- Code style configs: `.editorconfig`, `.eslintrc`, `.netanalyzers` in each service
- AGENTS.md files contain AI agent behavior rules for this project

## Run / Usage

### Before writing code:
1. Review [CODE_STYLE.md](./CODE_STYLE.md)
2. Review [ARCHITECTURE_PRINCIPLES.md](./ARCHITECTURE_PRINCIPLES.md)
3. Review [TESTING_STANDARDS.md](./TESTING_STANDARDS.md)

### Before committing:
1. Follow [GIT_WORKFLOW.md](./GIT_WORKFLOW.md)
2. Follow [COMMIT_MESSAGE_STANDARDS.md](./COMMIT_MESSAGE_STANDARDS.md)

### Before submitting PR:
1. Use [PR_STANDARDS.md](./PR_STANDARDS.md) checklist
2. Ensure docs updated per [DOCUMENTATION_STANDARD.md](../standards/DOCUMENTATION_STANDARD.md)

### For deployment:
1. Follow [DEPLOYMENT_CHECKLIST.md](./DEPLOYMENT_CHECKLIST.md)
2. Notify on Slack per [INCIDENT_RESPONSE.md](./INCIDENT_RESPONSE.md)

## Validation / Verification
- Code style: Run linters (eslint, roslyn analyzers, dotnet format)
- Documentation: Run `scripts/docs/audit.sh`
- Git: `git log` to verify commit message format
- PR: Check against [PR_STANDARDS.md](./PR_STANDARDS.md)

## Troubleshooting
- **Linter failing?** Review [CODE_STYLE.md](./CODE_STYLE.md) for rules
- **Doc audit failing?** Review [DOCUMENTATION_STANDARD.md](../standards/DOCUMENTATION_STANDARD.md)
- **PR stuck in review?** Check [PR_STANDARDS.md](./PR_STANDARDS.md)
- **Merge conflicts?** See [GIT_WORKFLOW.md](./GIT_WORKFLOW.md)

## Change Log
- 2026-04-12: Guidelines directory created with placeholder structure

## Ownership
- Platform Engineering
- Service Team Leads
- DevOps / SRE (for operational guides)
