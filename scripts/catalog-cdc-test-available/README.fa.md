[English](./README.md)

# تست CDC برای موجود شدن محصول

این اسکریپت یک سناریوی کامل «موجود شدن محصول» را در هر اجرا انجام می‌دهد:
1) در صورت ارائه مشخصات MinIO، آپلود دقیقاً یک تصویر،
2) ایجاد دقیقاً یک محصول،
3) ایجاد یک ردیف `INV.ItemStockSummary` برای یک انبار با مقدار `0`،
4) افزایش موجودی همان انبار به اندازه `+3` (قابل تنظیم).

هدف، تحریک انتشار ایونت `CatalogProductBecameAvailableIntegrationEvent` از مسیر CDC است.

## پیش‌نیازها

### وابستگی اسکریپتی
- ندارد

### ابزارهای خارجی
- `sqlcmd`
- `curl`
- دسترسی به SQL Server (`sepidarDB`)
- مشخصات MinIO اختیاری است؛ اگر ارسال نشود، آپلود تصویر skip می‌شود و سناریوی CDC SQL ادامه پیدا می‌کند.

## شروع سریع

```bash
cd scripts/catalog-cdc-test-available
chmod +x available.sh
./available.sh -p '3VaMFf&9QqN@' -a '<MINIO_USER>' -k '<MINIO_PASSWORD>'
```

### اجرای ویندوز

فایل `available.ps1` نسخه native ویندوز است. مقدار `StockRef` باید متناسب با
انبار فروشگاه مشتری ارسال شود؛ برای Yekson مقدار آن `2` است:

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\available.ps1 -Password '<SQL_PASSWORD>' -MinioEndpoint 'http://localhost:9001' `
  -AccessKey '<MINIO_USER>' -SecretKey '<MINIO_PASSWORD>' -StockRef 2
```

ابتدا `.\available.ps1 -DryRun` را اجرا کنید.

## گزینه‌ها

| فلگ | توضیح | پیش‌فرض |
|---|---|---|
| `-S, --server` | میزبان SQL Server | `localhost` |
| `-P, --port` | پورت SQL Server | `1433` |
| `-U, --user` | نام کاربری SQL | `sa` |
| `-p, --password` | رمز SQL | از `SQLSERVER_PASSWORD` |
| `-d, --database` | نام دیتابیس | `sepidarDB` |
| `-C, --creator` | مقدار Creator/LastModifier | `12` |
| `-u, --unit-ref` | مقدار UnitRef/SaleUnitRef | `1` |
| `-t, --title-prefix` | پیشوند عنوان محصول | `CDC Available Test Product` |
| `-c, --code-prefix` | پیشوند کد محصول | `CDC-AVAILABLE` |
| `-i, --image` | نام فایل تصویر در همین پوشه | `test.jpeg` |
| `-m, --minio-endpoint` | آدرس MinIO | `http://localhost:9000` |
| `-b, --bucket` | باکت MinIO | `nik-plus` |
| `-a, --access-key` | کلید دسترسی MinIO | از env |
| `-k, --secret-key` | کلید مخفی MinIO | از env |
| `-q, --quantity` | مقدار افزایش موجودی | `3` |
| `-s, --stock-ref` | `StockRef` انبار | `1` |
| `-f, --fiscal-year` | `FiscalYearRef` برای ردیف summary | `5` |
| `-n, --dry-run` | فقط نمایش برنامه اجرا | `false` |
| `-h, --help` | راهنما | - |

## متغیرهای محیطی

| متغیر | توضیح |
|---|---|
| `SQLSERVER_PASSWORD` | رمز SQL |
| `MINIO_ROOT_USER` / `MINIO_ACCESS_KEY` | کلید دسترسی MinIO |
| `MINIO_ROOT_PASSWORD` / `MINIO_SECRET_KEY` | کلید مخفی MinIO |
| `MINIO_ENDPOINT` | آدرس MinIO |
| `MINIO_BUCKET` | نام باکت |

## نکات

- گذار موجودی بر اساس `INV.ItemStockSummary.Quantity` برای هر انبار (`StockRef`) تولید می‌شود.
- شناسه‌های کالا و `ItemStockSummary` از Stored Procedure رسمی سپیدار یعنی `FMK.spGetNextId` گرفته می‌شوند.
- اسکریپت یک ردیف summary ایجاد می‌کند و همان ردیف را از `0` به `+N` افزایش می‌دهد.
- هر اجرا فقط یک محصول ثبت می‌کند؛ تصویر فقط در صورت ارسال مشخصات MinIO آپلود می‌شود.

## مجوز

MIT - مطابق `LICENSE` ریشه پروژه.

## Purpose

هدف اصلی و کاربرد این بخش یا ماژول.
## Scope

محدوده و بازه تاثیر این بخش.
## Prerequisites

پیش‌نیازهای لازم برای استفاده یا اجرای این بخش.
## Configuration

راهنمای تنظیمات و پیکربندی.
## Run / Usage

راهنمای اجرا و نحوه استفاده.
## Validation / Verification

فرآیند اعتبارسنجی و تصدیق.
## Troubleshooting

راهنمای حل مشکلات عام.
## Change Log

سابقه تغییرات و نسخه‌های این بخش.
## Ownership

مسئول و نگهداری.
