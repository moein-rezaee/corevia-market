[فارسی](./TESTING_STANDARDS.fa.md)

# Testing Standards

Last Updated: 2026-04-12
Owner: Platform Engineering
Status: Active
Version: 1.0.0

## Purpose
Define baseline testing standards across backend, frontend, and integration layers.

## Scope
- Unit, integration, and E2E baseline expectations
- CI quality gates
- Test coverage and reliability principles

## Prerequisites
- Access to repository test commands and CI jobs

## Configuration
- Related index: [README.md](./README.md)
- Related test guides: [../testing/README.md](../testing/README.md)

## Run / Usage
Apply this document as the default standard when writing tests and reviewing PRs.

## Validation / Verification
- Tests pass in local and CI environments.
- Critical flows have automated coverage.

## Troubleshooting
If tests are flaky, isolate async dependencies and stabilize fixtures.

## Change Log
- 2026-04-12: Initial testing standards guide created.

## Ownership
- Platform Engineering
- QA Team
