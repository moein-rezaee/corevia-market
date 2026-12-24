[English](./README.md) | [فارسی](./README.fa.md)

# نمونه‌های Sandbox دیدار

این پوشه خروجی sanitize شده smokeهای فاز ۱۲ را نگه می‌دارد. هیچ API key، token، secret یا داده شخصی خام نباید در این مسیر commit شود.

## اجرای smoke

API key را فقط در env قرار دهید:

```bash
export DIDAR_API_BASE_URL="https://app.didar.me/"
export DIDAR_API_KEY="..."
export DIDAR_SMOKE_PRODUCT_CODE="کد-محصول-تستی-یا-واقعی"
export DIDAR_SMOKE_DEAL_ID="شناسه-معامله-تستی"
dotnet run --project DidarSyncService/DidarSyncService.Tools.DidarSmoke/DidarSyncService.Tools.DidarSmoke.csproj
```

write smoke به صورت پیش‌فرض غیرفعال است. فقط در محیط مجاز تستی فعال شود:

```bash
export DIDAR_SMOKE_ENABLE_WRITE=true
export DIDAR_SMOKE_WRITE_PRODUCT_CODE="COREVIA-SMOKE-001"
export DIDAR_SMOKE_PRODUCT_CATEGORY_ID="شناسه-گروه-محصول-تستی"
dotnet run --project DidarSyncService/DidarSyncService.Tools.DidarSmoke/DidarSyncService.Tools.DidarSmoke.csproj
```

## خروجی‌های مورد انتظار

- `product-search.request.sanitized.json`
- `product-search.response.sanitized.json`
- `product-categories.response.sanitized.json`
- `deal-search.request.sanitized.json`
- `deal-search.response.sanitized.json`
- `deal-get.response.sanitized.json`، اگر `DIDAR_SMOKE_DEAL_ID` تنظیم شده باشد.
- `product-save.*.sanitized.json`، فقط وقتی write smoke فعال شده باشد.
- `didar-smoke-summary.sanitized.json`

بعد از اجرا، mapping نهایی fieldهای محصول/معامله باید از همین نمونه‌های sanitize شده در `contracts.fa.md` ثبت شود.
