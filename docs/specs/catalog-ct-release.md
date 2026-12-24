[فارسی](./catalog-ct-release.fa.md)

# Catalog CT release

## Purpose

Document the safe release-version source for the Catalog CT deployment.

## Scope

This applies to the Catalog image build and deployment jobs.

## Prerequisites

The Catalog API project version must be incremented for a new release.

## Configuration

The image version is read from `CatalogService.Api.csproj`; deployment writes
that validated version into the runtime `.env` on the destination host.

## Run / Usage

Push the change to `develop` and let the Market pipeline build and deploy the
Catalog image.

## Validation / Verification

The change-policy, documentation audit, build, and deployment jobs must pass.

## Troubleshooting

If the release policy rejects the change, verify that the csproj version is
higher than the previous release and that no secret `.env` is committed.

## Change Log

- 2026-09-16: Catalog CT release versioning was aligned with the project file.

## Ownership

Market service maintainers own this release configuration.
