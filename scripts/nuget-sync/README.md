# NuGet Sync for Nexus

[فارسی](./README.fa.md)

Synchronize NuGet packages used by this repository into Nexus and safely enforce a `hosted + proxy + group` setup.

## What this script does

- Ensures NuGet repositories exist in Nexus (safe and non-destructive):
  - hosted: `nuget-hosted`
  - proxy: `nuget.org-proxy`
  - group: `nuget-group`
- Keeps existing hosted packages intact (no delete/recreate flow).
- Ensures group members include hosted and proxy.
- Restores solution packages, scans project package references, and uploads missing packages to hosted.
- Checks package existence using Nexus Search API (not raw package URLs).

## Nexus OSS support

This flow is supported in Nexus Repository OSS (free edition). NuGet `hosted`, `proxy`, and `group` repositories are available and can be managed via REST API.

## Prerequisites

- Bash
- `dotnet`
- `curl`
- `jq`
- Nexus admin or repository-management credentials

## Quick start

```bash
cd scripts/nuget-sync
chmod +x nuget-sync.sh

# Ensure repos only (recommended first run)
./nuget-sync.sh --ensure-only -y

# Full sync
./nuget-sync.sh -y

# Dry run
./nuget-sync.sh --dry-run
```

## Key options

- `--ensure-only`: ensure hosted/proxy/group and exit
- `--ensure-repos`: ensure repos before sync (default)
- `--no-ensure-repos`: skip ensure step
- `--nexus-url`: base Nexus URL
- `--hosted-repo`, `--proxy-repo`, `--group-repo`: override repository names
- `--proxy-remote-url`: upstream URL for NuGet proxy
- `--url`: hosted upload URL override
- `--group-url`: group URL override
- `--check-repo`: repository used for existence checks (default: group)
- `--skip-restore`: skip restore
- `--dry-run`: no write changes

## Environment variables

- `NEXUS_URL`
- `NEXUS_HOSTED_REPO`
- `NEXUS_PROXY_REPO`
- `NEXUS_GROUP_REPO`
- `NEXUS_PROXY_REMOTE_URL`
- `NEXUS_REPO_URL`
- `NEXUS_GROUP_URL`
- `NEXUS_CHECK_REPO`
- `NEXUS_USER`
- `NEXUS_PASS`
- `PROJECT_ROOT`
- `NUGET_CACHE`

`NEXUS_USER` and `NEXUS_PASS` are required runtime inputs. The script has no repository-stored credential fallback.

## Safe behavior

- Existing `nuget-hosted` is never deleted or recreated.
- If `proxy` or `group` is missing, it is created.
- If group exists but members are incomplete, only group membership is updated.

## Example

```bash
./nuget-sync.sh \
  --nexus-url http://nexus.example.invalid:8081 \
  --hosted-repo nuget-hosted \
  --proxy-repo nuget.org-proxy \
  --group-repo nuget-group \
  --ensure-repos -y
```

## Purpose

This document provides operational and integration guidance for `nuget-sync`.

## Scope

- Service behavior overview
- Configuration and usage guidance
- Validation and troubleshooting references

## Configuration

- Use the configuration sections already documented above as the source of truth
- Keep secrets in environment variables

## Run / Usage

- Use the run commands and endpoint examples already documented in this file

## Validation / Verification

- Validate documented flows against the current implementation and `scripts/docs/audit.sh`

## Troubleshooting

- Check service logs, configuration values, and dependency connectivity first

## Change Log

- 2026-03-29: Standard sections added to align the README with repository documentation governance.

## Ownership

- nuget-sync team
