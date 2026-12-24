# سرویس فاکتور (Invoice Service)

[English](./README.md) | [فارسی](./README.fa.md)

> تریگر پایپلاین: به‌روزرسانی صرفاً مستنداتی برای اجرای مجدد استقرار (2026-03-13).

سرویس فاکتور مدیریت فاکتورهای فروش و رسیدهای دریافت را انجام می‌دهد و با سپیدار ERP از طریق پروایدرهای مختلف ارتباط برقرار می‌کند.

## مسئولیت‌ها

- **مدیریت فاکتور**: ایجاد، دریافت و لیست فاکتورهای فروش
- **عملیات گروهی**: ایجاد چندین فاکتور در یک درخواست
- **تبدیل پیش‌فاکتور به فاکتور**: تبدیل Quotation به Invoice
- **مدیریت رسید**: ایجاد رسید دریافت بر مبنای فاکتور

## پروایدرهای داده

این سرویس از دو پروایدر داده برای ارتباط با سپیدار پشتیبانی می‌کند:

| پروایدر | توضیح | کاربرد |
|---------|-------|--------|
| **Rest** (پیش‌فرض) | اتصال از طریق SepidarGateway REST API | تولید، عملیات کامل CRUD |
| **Database** | دسترسی مستقیم فقط-خواندنی به SQL Server | کوئری‌های سریع، گزارش‌گیری، بدون پشتیبانی نوشتن |

### انتخاب پروایدر

متغیر محیطی \`SEPIDAR_PROVIDER\` را تنظیم کنید:

\`\`\`env
# REST API (پیش‌فرض) - پشتیبانی کامل CRUD از طریق SepidarGateway
SEPIDAR_PROVIDER=Rest

# یا

# دسترسی مستقیم به DB - فقط خواندنی، کوئری‌های سریع‌تر
SEPIDAR_PROVIDER=Database
\`\`\`

## انتشار ایونت CT

- mapping مربوط به `SLS.Invoice` و `RPA.ReceiptHeader` از طریق اکستنشن جدید CT در Kit در `InvoiceService.Infrastructure` ثبت می‌شود.
- وقتی `ServiceProvider:DefaultProvider=SepidarDB` و `CT:Enabled=true` باشد، InvoiceService از SQL Server Change Tracking استفاده می‌کند و eventهای تایید را بر اساس تصویر فعلی رکورد تاییدشده از مسیر EventBus منتشر می‌کند. در حالت `SepidarRest`، CT اصلاً ثبت یا اجرا نمی‌شود.
- `CT:AutoEnable=true`، CT دیتابیس و جدول‌های mapping‌شده را در SQL Server Express و SQL Server کامل خودکار فعال می‌کند و retention/cleanup محدود دارد؛ این مسیر هیچ CDCای را فعال یا مصرف نمی‌کند.
- مقدار پیش‌فرض وضعیت تایید `2` است؛ اگر نصب سپیدار مقدار دیگری دارد، `InvoiceApproval:ApprovedStateRefs` باید در Consul/runtime config override شود.
- بعد از تایید، مکانیزم فقط وقتی فعال می‌شود که یکی از کلیدهای تنظیم‌شده در توضیحات فاکتور وجود داشته باشد: `POS_AND_PAYMENT_GATEWAY` برای مسیر POS و درگاه/پیامک آینده، `POS_ONLY` برای فقط POS، و `RECEIPT_ONLY` برای صدور مستقیم رسید دریافت بدون POS و درگاه. در مسیرهای POS، مشتری فهرست پوزهای قابل پشتیبانی را با `{ Code, Type }` و یک پوز پیش‌فرض تنظیم می‌کند. اگر چند پوز وجود داشته باشد، کنار کلید اجرا می‌توان `POS_DEVICE:<code>` یا `POS_TYPE:<type>` بدون ابهام را در توضیحات آورد؛ برای یک پوز این selector اختیاری است. در حالت `RECEIPT_ONLY` رسید تاییدشده ایجاد می‌شود و CT اعلامیه پرداخت و کسر از حساب تفصیلی ادامه پیدا می‌کند. اگر هیچ کلیدی وجود نداشته باشد، فقط فاکتور صادرشده باقی می‌ماند و هیچ بخش دیگری از مکانیزم اجرا نمی‌شود.
- مسیر کامل وابسته عبارت است از: CT تایید فاکتور، انتشار `InvoiceApprovedIntegrationEvent`، تشخیص کلید توضیحات، ایجاد سند حسابداری فاکتور در صورت فعال بودن سیاست مشتری، ایجاد `RPA.ReceiptHeader` و `RPA.ReceiptDraft`، ایجاد سند حسابداری رسید، سپس CT رسید تاییدشده و انتشار `PaymentNoticeApprovedIntegrationEvent`. اعلامیه پرداخت فقط پس از کنترل وجود سندهای قبلی پردازش می‌شود و در پایان کسر از حساب تفصیلی انجام می‌شود.
- در provider نوع `SepidarDB`، نبود هر پیش‌نیاز باعث توقف همان گام و ثبت خطای مشخص می‌شود؛ اعلامیه پرداخت اسناد قبلی را ایجاد نمی‌کند. مبلغ خالص فاکتور از `GNR.Party.CustomerRemaining` کم می‌شود و marker idempotency در جدول `Corevia.InvoicePaymentNoticeAccountingApplied` ثبت می‌شود. این handler حسابداری مستقیم برای provider نوع REST register نمی‌شود.
- event-auth با `AddServiceEventAuth()` و `ServiceAuth:EventAuthEnabled=true` فعال است. فراخوانی محلی POS به `/v1/api/pos/purchase/callback` از M2M استفاده نمی‌کند، چون endpoint شروع پرداخت قرارداد callback-token خود را دارد و وابستگی به Identity نباید ارسال درخواست را متوقف کند.
- credentialهای SQL Server، RabbitMQ و service-auth باید از Vault یا env secret بیایند و در سورس config قرار نگیرند.

## اندپوینت‌ها

### فاکتورها

| متد | مسیر | توضیح | احراز هویت | Rest | DB |
|-----|------|-------|------------|------|-----|
| GET | \`/v1/api/Invoice/{id}\` | دریافت فاکتور با شناسه | الزامی | ✅ | ✅ |
| GET | \`/v1/api/Invoice/Paged\` | لیست فاکتورها با فیلتر | الزامی | ✅ | ✅ |
| POST | \`/v1/api/Invoice\` | ایجاد فاکتور | الزامی | ✅ | ❌ |
| POST | \`/v1/api/Invoice/Batch\` | ایجاد چند فاکتور | الزامی | ✅ | ❌ |
| POST | \`/v1/api/Invoice/BasedOnQuotation\` | ایجاد فاکتور از پیش‌فاکتور | الزامی | ✅ | ❌ |
| POST | \`/v1/api/Invoice/BasedOnOrder\` | ایجاد فاکتور از سفارش (501) | الزامی | ❌ | ❌ |

### من (کاربر جاری)

| متد | مسیر | توضیح | احراز هویت |
|-----|------|-------|------------|
| GET | \`/v1/api/Me/Invoices\` | فاکتورهای من | الزامی |
| GET | \`/v1/api/Me/Invoices/{id}\` | فاکتور من با شناسه | الزامی |

### رسیدها

| متد | مسیر | توضیح | احراز هویت | Rest | DB |
|-----|------|-------|------------|------|-----|
| POST | \`/v1/api/Receipt/BasedOnInvoice\` | ایجاد رسید از فاکتور | الزامی | ✅ | ❌ |

### وب‌هوک پرداخت POS

| متد | مسیر | توضیح | احراز هویت |
|-----|------|-------|------------|
| POST | \`/v1/api/PosPaymentWebhook/Confirm\` | تایید پرداخت موفق POS و ایجاد idempotent رسید فاکتور | توکن M2M متعلق به `pos-service` با scope برابر `invoice.payment.confirm` |
| POST | \`/v1/api/PosPaymentWebhook/Callback/{callbackToken}\` | adapter متعلق به InvoiceService برای قرارداد callback فعلی POS | callback token یک‌بارمصرف و opaque |

## پیکربندی

### appsettings.json (غیرحساس)

\`\`\`json
{
  "Swagger": {
    "Title": "Invoice Service API",
    "Version": "v1"
  },
  "Jwt": {
    "Issuer": "IdentityService",
    "Audience": "OnlineShop"
  },
  "Cache": {
    "DefaultProvider": "Redis"
  },
  "Sepidar": {
    "Provider": "Rest",
    "Cache": {
      "InvoicesMinutes": 10,
      "InvoicesSnapshotMinutes": 30
    }
  },
  "SepidarDb": {
    "ProviderName": "sepidar",
    "CommandTimeoutSeconds": 30
  },
  "HttpClientRest": {
    "TimeoutSeconds": 30,
    "RetryCount": 3,
    "RetryBaseDelayMilliseconds": 500
  }
}
\`\`\`

### .env (حساس)

\`\`\`env
ASPNETCORE_URLS=http://+:5272
INVOICE_APP_VERSION=1.0.124

# انتخاب پروایدر: "Rest" یا "Database"
SEPIDAR_PROVIDER=Rest

# پروایدر REST API (وقتی SEPIDAR_PROVIDER=Rest)
SEPIDAR_BASE_URL=http://sepidar-gateway:5090

# پروایدر دیتابیس (وقتی SEPIDAR_PROVIDER=Database)
SQLSERVER_HOST=localhost
SQLSERVER_PORT=1433
SQLSERVER_USER=sa
SQLSERVER_PASSWORD=YourPassword
SQLSERVER_DB=sepidarDB

JWT_SECRET=your-jwt-secret
REDIS_HOST=redis
REDIS_PORT=6379
CACHE_ENCRYPTION_KEY=your-encryption-key
IDENTITY_BASE_URL=http://identity-service:5270
SERVICE_AUTH_CLIENT_ID=invoice-service
SERVICE_AUTH_CLIENT_SECRET=your-service-secret
POS_BASE_URL=http://localhost:5273
INVOICE_BASE_URL=http://invoice-service:5272
\`\`\`

`INVOICE_BASE_URL` باید از سمت POS قابل دسترسی باشد. InvoiceService از این مقدار برای ساخت callback URL ارسالی به endpoint موجود POS یعنی `/v1/api/pos/purchase/callback` استفاده می‌کند.

## ساختار پروژه

- \`InvoiceService.Api\` - کنترلرها، قراردادها، Program.cs
- \`InvoiceService.Contracts\` - قراردادهای ایونت یکپارچه‌سازی
- \`InvoiceService.Application\` - هندلرهای CQRS، DTOها، Validatorها
- \`InvoiceService.Domain\` - موجودیت‌ها، پورت‌ها (اینترفیس‌ها)
- \`InvoiceService.Infrastructure\` - انتخاب پروایدر و زیرساخت مشترک
- \`InvoiceService.Infrastructure.SepidarRest\` - پروایدر REST API از طریق SepidarGateway
- \`InvoiceService.Infrastructure.SepidarDB\` - پروایدر دیتابیس مستقیم SQL Server (فقط خواندنی)

## ادغام با سپیدار

### پروایدر REST (پیش‌فرض)

این سرویس اندپوینت‌های زیر سپیدار را از طریق SepidarGateway پروکسی می‌کند:

- \`GET /v1/api/Invoices/\` - لیست فاکتورها
- \`GET /v1/api/Invoices/{id}\` - جزئیات فاکتور
- \`POST /v1/api/Invoices/\` - ایجاد فاکتور
- \`POST /v1/api/Invoices/Batch/\` - ایجاد گروهی فاکتور
- \`POST /v1/api/Invoices/BasedOnQuotation/\` - ایجاد از پیش‌فاکتور
- \`POST /v1/api/Receipts/BasedOnInvoice/\` - ایجاد رسید

### پروایدر دیتابیس

دسترسی مستقیم به دیتابیس SQL Server سپیدار:

- جدول \`SLS.Invoice\` - سربرگ فاکتور
- جدول \`SLS.InvoiceItem\` - اقلام فاکتور
- جدول \`TRS.Receipt\` - داده رسید (فقط خواندنی)

**توجه**: پروایدر دیتابیس فقط خواندنی است و برای تمام عملیات نوشتن کد 501 Not Implemented برمی‌گرداند.

## اجرا

### لوکال

\`\`\`bash
cd InvoiceService/InvoiceService.Api
dotnet run
\`\`\`

- وضعیت: \`http://localhost:5272/\`
- Swagger: \`http://localhost:5272/swagger\`

### Docker Compose

\`\`\`bash
cd InvoiceService
docker compose up --build
\`\`\`

## نکات

- **BasedOnOrder**: کد 501 (پیاده‌سازی نشده) برمی‌گرداند چون سپیدار از ایجاد مستقیم فاکتور از سفارش پشتیبانی نمی‌کند. به جای آن از \`BasedOnQuotation\` استفاده کنید.
- **فیلتر CustomerId**: اندپوینت‌های \`Me\` به طور خودکار بر اساس شناسه کاربر جاری از JWT فیلتر می‌کنند.
- **مسیر داغ resolve مشتری**: \`Me/Invoices\` از قرارداد cache-backed مربوط به \`Customer/ByPhone\` استفاده می‌کند و در هر درخواست \`fresh=true\` را اجبار نمی‌کند.
- **پروایدر دیتابیس**: برای کوئری‌های سریع فقط خواندنی و گزارش‌گیری استفاده کنید. از job‌های cache warmup پشتیبانی نمی‌کند.
- **پروایدر REST**: برای تولید با پشتیبانی کامل CRUD و cache warmup استفاده کنید.

<!-- OPS_BASELINE_2026_02_17_FA -->
## خط‌مشی عملیاتی (2026-02-17)

- سیاست ری‌استارت Docker در فایل‌های compose سرویس‌ها یکپارچه و روی `restart: always` تنظیم شده است.
- محدودیت منابع سرویس‌ها از compose کنترل می‌شود (`deploy.resources.limits`) و باید با رفتار محیط واقعی هم‌راستا بماند.
- برای نگهداری و پاکسازی محیط واقعی، از اسکریپت `scripts/cleaner/remote-cleaner.sh` روی لوکال استفاده کنید تا دستورات روی سرور اجرا شوند.
- بررسی دوره‌ای پیشنهادی:
  - `./scripts/cleaner/remote-cleaner.sh status`
  - `./scripts/cleaner/remote-cleaner.sh once`

## Purpose
هدف این سند ارائه راهنمای دقیق، به‌روز و قابل اتکا برای این بخش است.

## Scope
این سند محدوده استفاده عملیاتی، نگهداری و مرزهای یکپارچه‌سازی را پوشش می‌دهد.

## Prerequisites
- پیش‌نیازهای اجرا نصب شده باشند.
- مقادیر محیطی لازم تنظیم شده باشند.
- دسترسی‌های موردنیاز فراهم باشد.

## Configuration
- مقادیر حساس اجرا باید در env اصلی/واقعی نگهداری شوند.
- نسخه پروژه و نسخه env اصلی باید همگام باشند.

## Run / Usage
- از دستورات و جریان‌های اجرایی همین سند استفاده کنید.
- در صورت وجود، اسکریپت‌های پروژه را مبنا قرار دهید.

## Validation / Verification
- رفتار را با تست‌ها/health-checkهای موجود بررسی کنید.
- کیفیت مستندات را با `scripts/docs/audit.sh` اعتبارسنجی کنید.

## Troubleshooting
- لاگ سرویس و تغییرات اخیر کانفیگ/نسخه را بررسی کنید.
- قبل از rollback، مقادیر env اصلی را دوباره اعتبارسنجی کنید.

## Change Log
- 2026-04-23: refresh اجباری \`fresh=true\` از lookupهای \`Me/Invoices\` حذف شد تا self-service فاکتور روی snapshot کش‌شده مشتری تکیه کند.
- 2026-02-17: تکمیل ساختاری سکشن‌های استاندارد طبق حاکمیت مستندسازی.

## Ownership
- Owner: Platform Engineering
