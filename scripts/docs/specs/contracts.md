[فارسی](contracts.fa.md)
# Scripts Contracts Spec

[English](./contracts.md) | [فارسی](./contracts.fa.md)

- CLI flags must be explicit and documented.
- `--help` output must reflect actual behavior.
- Remote execution scripts must show target and command context.
- Cleaner scripts must support status/start/stop/once/monitor contracts.
- Cleaner host-file cleanup must be explicit opt-in and limited to documented temporary/build artifacts, nginx access/error log truncation, and apt package cache cleanup.
- Cleaner host-file cleanup must not remove service data directories, Docker volumes, database files, Nexus blob data, GitLab data, or MinIO data.
- Cleaner workspace cleanup must resolve the containing repository workspace by default and allow override through `CLEANER_WORKSPACE_DIR` or `--workspace-dir`.
- NuGet sync script must provide a non-destructive repository ensure flow for Nexus:
  - keep hosted packages intact,
  - create proxy/group when missing,
  - keep group members synchronized with hosted + proxy.
- NuGet package existence checks must use Nexus REST search APIs, not raw package URL assumptions.
- Nexus image retention script must:
  - target internal service image repositories explicitly,
  - keep only the latest N semantic version tags (default N=2),
  - produce a pre-delete report per image before any destructive action,
  - delete older tags by manifest digest,
  - support dry-run and confirmation before destructive actions,
  - produce a post-execution report that includes deleted, not-deleted, and currently existing semantic tags.
- Catalog CDC test insert script must:
  - upload exactly one image to MinIO before SQL insert, using the generated product code path,
  - generate a valid single-row `INV.Item` insert for `sepidarDB`,
  - support explicit SQL connection flags and password from env,
  - support explicit MinIO endpoint/bucket/credentials from flags or env,
  - print generated SQL in dry-run mode without executing.
- Catalog CDC available test script must:
  - upload exactly one image to MinIO before SQL changes when MinIO credentials are provided,
  - skip image upload and continue the SQL CDC scenario when MinIO credentials are omitted,
  - create one product and force warehouse stock transition `0 -> +N` (`N` default `3`) via `INV.ItemStockSummary`,
  - execute transition per warehouse (`StockRef`) instead of relying on `INV.Item` stock columns.

Last Updated: 2026-04-28
