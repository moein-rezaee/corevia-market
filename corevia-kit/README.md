[فارسی](./README.fa.md)

# Pinned Corevia Kit Source

## Purpose

This directory holds the pinned `Corevia.Kit.DatabaseConnection` source needed to build Identity in Market while the NuGet package is unavailable.

## Scope

The package projects are copied from the Corevia Kit revision recorded in `UPSTREAM.yml`. The root README is a local note because the Kit repository README links to documents outside this source mirror.

## Prerequisites

.NET 9 SDK and the Market NuGet configuration are required to restore and build the Identity projects.

## Configuration

Do not edit vendored package code in Market. Update `UPSTREAM.yml` when synchronizing it from Corevia Kit.

## Run / Usage

Identity references these projects through `IdentityService.Infrastructure.Database.csproj`; the Market CI pipeline restores and builds them with the rest of Identity.

## Validation / Verification

Run the Identity MCP tests and build `IdentityService.Api` after changing the pinned source revision.

## Troubleshooting

If a project reference is missing, compare the vendored files with the revision and source path in `UPSTREAM.yml`.

## Change Log

The original package changelog is in `packages/DatabaseConnection/docs/specs/changelog.md` and its Persian pair.

## Ownership

Corevia Kit owns the package source; Market keeps this pinned copy for reproducible builds until the package is published to Nexus.
