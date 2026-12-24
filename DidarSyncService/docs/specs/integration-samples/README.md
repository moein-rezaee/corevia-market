[فارسی](./README.fa.md) | [English](./README.md)

# Didar Sandbox Samples

This folder stores sanitized outputs from Phase 12 smoke runs. No API key, token, secret, or raw personal data may be committed here.

## Running Smoke Tests

Provide the API key only through environment variables:

```bash
export DIDAR_API_BASE_URL="https://app.didar.me/"
export DIDAR_API_KEY="..."
export DIDAR_SMOKE_PRODUCT_CODE="test-or-real-product-code"
export DIDAR_SMOKE_DEAL_ID="test-deal-id"
dotnet run --project DidarSyncService/DidarSyncService.Tools.DidarSmoke/DidarSyncService.Tools.DidarSmoke.csproj
```

Write smoke is disabled by default. Enable it only in an approved test environment:

```bash
export DIDAR_SMOKE_ENABLE_WRITE=true
export DIDAR_SMOKE_WRITE_PRODUCT_CODE="COREVIA-SMOKE-001"
export DIDAR_SMOKE_PRODUCT_CATEGORY_ID="test-product-category-id"
dotnet run --project DidarSyncService/DidarSyncService.Tools.DidarSmoke/DidarSyncService.Tools.DidarSmoke.csproj
```

## Expected Outputs

- `product-search.request.sanitized.json`
- `product-search.response.sanitized.json`
- `product-categories.response.sanitized.json`
- `deal-search.request.sanitized.json`
- `deal-search.response.sanitized.json`
- `deal-get.response.sanitized.json`, when `DIDAR_SMOKE_DEAL_ID` is configured.
- `product-save.*.sanitized.json`, only when write smoke is enabled.
- `didar-smoke-summary.sanitized.json`

After each run, final product/deal field mapping must be recorded from these sanitized samples in `contracts.md`.
