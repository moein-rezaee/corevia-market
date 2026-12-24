[فارسی](./README.fa.md)

# Catalog CDC Available Test

Reusable script to run one full "product became available" CDC scenario:
1) optionally upload exactly one image to MinIO,
2) create exactly one product,
3) create one `INV.ItemStockSummary` row for a warehouse with quantity `0`,
4) increase warehouse quantity by `+3` (configurable).

This is designed to trigger `CatalogProductBecameAvailableIntegrationEvent` via CDC.

## Purpose
Provide a deterministic script for the "product became available" CDC scenario.

## Scope
- Single product creation per run; image upload is optional
- Single stock summary transition from `0` to `+N`
- CDC availability event trigger validation

## Prerequisites

### Script Dependencies
- None

### External Tools
- `sqlcmd` (Microsoft SQL Server tools)
- `curl`
- Access to SQL Server (`sepidarDB`)
- Optional MinIO credentials with write access; if omitted, image upload is skipped and the SQL CDC scenario still runs

## Quick Start

```bash
cd scripts/catalog-cdc-test-available
chmod +x available.sh
./available.sh -p '3VaMFf&9QqN@' -a '<MINIO_USER>' -k '<MINIO_PASSWORD>'
```

### Windows PowerShell

Use `available.ps1` on Windows. Set `-StockRef` to the customer's store
warehouse; for Yekson it is `2`.

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\available.ps1 -Password '<SQL_PASSWORD>' -MinioEndpoint 'http://localhost:9001' `
  -AccessKey '<MINIO_USER>' -SecretKey '<MINIO_PASSWORD>' -StockRef 2
```

Use `.\available.ps1 -DryRun` to inspect the planned transition first.

## Options

| Flag | Description | Default |
|---|---|---|
| `-S, --server` | SQL Server host | `localhost` |
| `-P, --port` | SQL Server port | `1433` |
| `-U, --user` | SQL username | `sa` |
| `-p, --password` | SQL password | from `SQLSERVER_PASSWORD` env |
| `-d, --database` | Database name | `sepidarDB` |
| `-C, --creator` | Creator/LastModifier value | `12` |
| `-u, --unit-ref` | UnitRef/SaleUnitRef value | `1` |
| `-t, --title-prefix` | Product title prefix | `CDC Available Test Product` |
| `-c, --code-prefix` | Product code prefix | `CDC-AVAILABLE` |
| `-i, --image` | Image filename in this folder | `test.jpeg` |
| `-m, --minio-endpoint` | MinIO endpoint | `http://localhost:9000` |
| `-b, --bucket` | MinIO bucket | `nik-plus` |
| `-a, --access-key` | MinIO access key | from env |
| `-k, --secret-key` | MinIO secret key | from env |
| `-q, --quantity` | Stock increment quantity | `3` |
| `-s, --stock-ref` | Warehouse `StockRef` | `1` |
| `-f, --fiscal-year` | `FiscalYearRef` for summary row | `5` |
| `-n, --dry-run` | Print plan without execution | `false` |
| `-h, --help` | Show help | - |

## Environment Variables

| Variable | Description |
|---|---|
| `SQLSERVER_PASSWORD` | SQL password fallback |
| `MINIO_ROOT_USER` / `MINIO_ACCESS_KEY` | MinIO access key fallback |
| `MINIO_ROOT_PASSWORD` / `MINIO_SECRET_KEY` | MinIO secret key fallback |
| `MINIO_ENDPOINT` | MinIO endpoint fallback |
| `MINIO_BUCKET` | Bucket fallback |

## Configuration
- SQL host/port/user/password and MinIO endpoint/bucket/keys are configurable via flags/env.
- Stock transition parameters are configurable via `--stock-ref`, `--fiscal-year`, and `--quantity`.

## Run / Usage
- Execute `available.sh` with SQL credentials. Add MinIO credentials only when the image is part of the test.
- Use `--dry-run` for plan inspection before applying writes.

## Validation / Verification
- Verify summary row quantity changes from `0` to `+N`.
- Verify CDC publishes `CatalogProductBecameAvailableIntegrationEvent`.
- Verify script exits with code `0`.

## Notes

- Availability transition is generated from `INV.ItemStockSummary.Quantity` per warehouse (`StockRef`).
- `ItemID` and `ItemStockSummaryID` are allocated through Sepidar's `FMK.spGetNextId` procedure.
- Script inserts one summary row and updates that row from `0` to `+N`.
- One run = one product; an image is uploaded only when MinIO credentials are supplied.

## Troubleshooting
- If SQL update fails, validate SQL connectivity and stock references.
- If image upload fails, validate MinIO endpoint/bucket credentials.
- If event is missing, inspect CDC connector and consumer logs.

## Change Log
- 2026-04-12: Standardized README sections to required documentation format.

## Ownership
- Platform Engineering
- Catalog Platform Team

## License

MIT License - see repository root `LICENSE`.
