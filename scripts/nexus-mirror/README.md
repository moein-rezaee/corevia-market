[فارسی](./README.fa.md)



```bash
cd scripts/nexus-mirror
chmod +x nexus-mirror.sh

./nexus-mirror.sh --list

./nexus-mirror.sh -y

./nexus-mirror.sh --all -y

./nexus-mirror.sh nginx minio pgadmin -y
```


|------|-------|


|------|------|---------|


```bash
./nexus-mirror.sh --list
```


```bash
./nexus-mirror.sh --registry 127.0.0.1:8082 --all -y
```


```bash
./nexus-mirror.sh --services nginx,postgres,redis -y
```


```bash
./nexus-mirror.sh --platform linux/amd64 --all -y
```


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
