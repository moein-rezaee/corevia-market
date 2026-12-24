[فارسی](./identity-mcp-ci-validation.fa.md)

# Identity MCP CI Validation

Status: Active

## Purpose

The first real Corevia MCP runtime migration is owned by IdentityService. Its merge-request validation is intentionally isolated from image publication, deployment, Gateway mutation, and customer rollout.

## Scope

This contract covers the targeted merge-request gate for the first real IdentityService MCP runtime migration. It does not cover image publication, deployment, Gateway mutation, AD/LDAP or Keycloak integration, or customer rollout.

## Prerequisites

- The canonical Nexus NuGet group is available to the runner.
- The branch contains the Corevia MCP manifest and the `IdentityService.Mcp` test project.

## Configuration

The job uses `nexus.example.invalid:8083/dotnet/sdk:9.0` and creates a job-local NuGet configuration through `.ci/create-nuget-config.sh`. It is triggered for the MCP runtime and its direct Application, infrastructure, shared bootstrap, solution, or CI contract changes.

The companion Standard gate uses the versioned internal image `nexus.example.invalid:8083/corevia/bootstrap-installer-ci:1.0.0`, which supplies Ruby, Git, CA certificates, and the .NET SDK. It does not depend on an unmirrored public `ruby:*` image or runtime APT/internet installation. The pinned Standards checkout uses the platform's internal GitLab HTTP route (`http://192.0.2.2:8088`) with the GitLab Job Token; the public GitLab hostname is not used by the Runner for this checkout.

## Run / Usage

The `validate:identity-mcp-runtime` job runs when the Identity MCP runtime or its direct Application, infrastructure, shared bootstrap, solution, or CI contract changes. It:

- restores the MCP test project from the canonical Nexus NuGet group;
- builds `IdentityService.Mcp` in Release mode;
- runs the MCP test suite;
- prints the project reference boundary and fails if the MCP project references `IdentityService.Api`;
- fails if MCP source reaches controllers, HTTP clients, Entity Framework, repositories, SQL, or direct data access.

The job must not publish an image, deploy a service, mutate a Gateway, or perform a customer rollout.

The companion `validate:identity-mcp-standard` job uses the pinned Corevia Standards checkout and runs the service facade, MCP contract, API/MCP parity, source-create, and source-migrate validators from `.ci/validate-identity-mcp-contract.sh` through Bash. It fails closed when a new API authorization permission lacks its MCP mapping, when a Tool is orphaned/unusable, when restrictions drift, or when a prohibited protocol operation becomes exposable. API and MCP grants are intentionally separate.

## Validation / Verification

The runtime gate restores the MCP test project, builds `IdentityService.Mcp` in Release mode, runs the MCP test suite, prints the project reference boundary, and fails if the project references `IdentityService.Api` or if MCP source reaches controllers, HTTP clients, Entity Framework, repositories, SQL, or direct data access. The Standard gate independently validates the 41-entry permission catalog, 36 active Tools, five non-exposable protocol bindings, lifecycle Pattern, and fail-closed parity rules.

The local equivalent is:

```text
dotnet test IdentityService/IdentityService.Mcp.Tests/IdentityService.Mcp.Tests.csproj --configuration Release
```

## Architecture contract

`IdentityService.Mcp` is a sibling adapter. Tools call Identity Application/MediatR use cases directly and enforce the Corevia MCP manifest, server-owned execution context, Self/Admin/Delegated authorization, tenant boundary, approval, audit, redaction, and transport rules.

## Troubleshooting

If the job cannot restore packages, verify Nexus runner connectivity and the job-local NuGet configuration. If the boundary check fails, move the dependency behind Identity Application/MediatR; do not route MCP through the API/controller or add direct data access.

## Change Log

 - 2026-08-29: Added the targeted Identity MCP runtime CI gate and its repository-level governance contract.
 - 2026-08-29: Switched the Standard validation job to the versioned internal Corevia CI image because the platform Registry does not publish the public `ruby:*` image path.
 - 2026-08-29: Switched the pinned Standards checkout to the platform's internal GitLab HTTP route (`192.0.2.2:8088`) with the GitLab Job Token because the Runner cannot use the public GitLab hostname for this checkout.
 - 2026-08-29: Execute the Standards validator explicitly with Bash because its contract uses `pipefail` and is not POSIX `sh` compatible.

Because the CI workflow is repository-level governance, this spec and the root `package.json` version are updated together with the workflow. The Identity runtime release version remains owned by the Identity project sources.

## Ownership

IdentityService team owns the MCP implementation and targeted gate. Platform Engineering owns runner, Nexus, and full-repository baseline findings. Local tests and targeted CI prove the Identity MCP implementation; external mutations require their own evidence and approval gate.
