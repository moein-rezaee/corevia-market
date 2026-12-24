# Scripts Acceptance Spec

[English](./acceptance.md) | [فارسی](./acceptance.fa.md)

- Help command works.
- Dry-run mode works where supported.
- Error cases return non-zero and clear message.
- Remote cleaner operations run from local and apply on server.
- Cleaner `--help` documents host-cleanup flags and `--workspace-dir`.
- Cleaner `--dry-run --host-cleanup` reports intended host-file cleanup without deleting or truncating files.
- Cleaner host cleanup skips apt cache cleanup with a warning when neither root nor passwordless sudo is available.
- NuGet ensure-only mode verifies/creates hosted + proxy + group without deleting hosted packages.
- NuGet defaults for restore/build target Nexus group endpoint.
- NuGet sync can verify package existence through Nexus search and continue with deterministic upload behavior.
- Nexus image retention script lists keep/delete candidates in dry-run mode.
- Nexus image retention script keeps the latest two semantic versions by default and skips non-semver tags.
- Nexus image retention script requires explicit confirmation (or `-y`) before delete operations.
- Nexus image retention script prints a pre-delete report before asking for confirmation.
- Nexus image retention script prints a post-execution report with deleted, not-deleted (with reason), and current semantic tags.
- Catalog CDC test insert script `--help` reflects actual options.
- Catalog CDC test insert script `--dry-run` prints SQL and exits without DB writes.
- Catalog CDC test insert script uploads one image to MinIO first, then inserts one product row successfully with valid SQL connection parameters.
- Catalog CDC create smoke-test script verifies queue purge + insert + publish/consume log evidence for the same product code.
- Catalog CDC available script uploads one image, inserts one product, then performs warehouse stock transition `0 -> +3` (or configured quantity) through `INV.ItemStockSummary`.

Last Updated: 2026-04-28
