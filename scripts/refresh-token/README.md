[فارسی](./README.fa.md)

# Refresh Token Script - NikPlus


```bash
./refresh-token.sh <refresh_token> [options]
```


```bash
./refresh-token.sh eyJhbGciOi... --json
./refresh-token.sh eyJhbGciOi... -s 192.168.1.100 -p 5270
```


- curl

---

**English**

This script refreshes your access/refresh token using your current refresh token.

Usage and options are the same as above.
## Purpose
This document exists to provide actionable, up-to-date guidance for this component.

## Scope
This document covers operational usage, maintenance expectations, and integration boundaries.

## Prerequisites
- Required runtime dependencies are installed.
- Required environment values are configured.
- Required access permissions are available.

## Configuration
- Keep runtime-sensitive values in real/main environment files.
- Keep version values synchronized between project version source and main environment.

## Run / Usage
- Follow the commands and workflows already documented in this file.
- Use repository scripts where available.

## Validation / Verification
- Validate behavior with existing test/health-check commands.
- Validate docs quality with: `scripts/docs/audit.sh`.

## Troubleshooting
- Check service logs and recent config/version changes.
- Re-verify main environment values before rollback decisions.

## Change Log
- 2026-02-17: Standard sections normalized by documentation governance automation.

## Ownership
- Owner: Platform Engineering
