[English](./README.md) | [فارسی](./README.fa.md)

# SepidarGateway (فارسی)


سرویس SepidarGateway یک گیت‌وی سبک برای رجیستر دستگاه و لاگین کاربر در سپیدار است و هم‌زمان تعدادی از اندپوینت‌های REST سپیدار را از طریق Ocelot به‌صورت شفاف پروکسی می‌کند.

## مسیرها
- رجیستر دستگاه + لاگین کاربر (داخلی گیت‌وی):
  - `POST /gateway/v1/api/Devices/Register`
  - بدنه: `{ "serial": "ABC123456" }`
- سلامت:
  - `GET /gateway/v1/api/Health`
- پروکسی مستقیم به سپیدار (نمونه):
  - `GET /v1/api/General/GenerationVersion` → `/api/General/GenerationVersion` روی سپیدار
  - سایر مسیرها طبق `SepidarGateway/SepidarGateway.Api/ocelot.json`

## مدل‌های اصلی سپیدار (خلاصه‌ی PDF)

منبع رسمی: فایل `SepidarGateway/sepidar-e-commerce-web-service-v1.0.0.pdf`.  
در Swagger پروژه (فایل `SepidarGateway.Api/Swagger/OcelotProxyDocumentFilter.cs`) اسکیمای زیر برای اندپوینت‌های مورد نیاز استفاده شده است.

### Quotations (پیش‌فاکتور)

- لیست پیش‌فاکتورها: `GET /v1/api/Quotations`
  - خروجی: آرایه‌ای از شیء زیر (اقلام ارسال نمی‌شوند):
    - `ID:int`
    - `GUID:string?`
    - `Number:int`
    - `Date:datetime`
    - `Closed:bool`
    - `CurrencyRef:int`
    - `CustomerRef:int`
    - `AddressRef:int`
    - `SaleTypeRef:int`
    - `DiscountOnCustomer:double`
    - `Price:double`
    - `Discount:double`
    - `Tax:double`
    - `Duty:double`
    - `Addition:double`
    - `NetPrice:double`
    - `Description:string?`
    - `ExpirationDate:datetime?`

- دریافت یک پیش‌فاکتور: `GET /v1/api/Quotations/{id}`
  - خروجی: همان فیلدهای بالا به‌علاوه:
    - `Items:QuotationItem[]`
    - `QuotationItem`:
      - `QuotationItemID:int`
      - `RowID:int`
      - `ItemRef:int`
      - `TracingRef:int?`
      - `StockRef:int`
      - `Quantity:double`
      - `SecondaryQuantity:double?`
      - `Fee:double`
      - `Price:double`
      - `Description:string?`
      - `PriceInfoPercentDiscount:double`
      - `PriceInfoPriceDiscount:double`
      - `PriceInfoDiscountRate:double`
      - `AggregateAmountPercentDiscount:double`
      - `AggregateAmountPriceDiscount:double`
      - `AggregateAmountDiscountRate:double`
      - `IsAggregateDiscountInvoiceItem:bool`
      - `CustomerDiscount:double`
      - `CustomerDiscountRate:double`
      - `Discount:double`
      - `DiscountParentRef:int`
      - `Tax:double`
      - `Duty:double`
      - `Addition:double`
      - `NetPrice:double`

- ثبت پیش‌فاکتور: `POST /v1/api/Quotations/`
  - ورودی (بدنه): `Quotation_New`
    - `GUID:string`
    - `CurrencyRef:int`
    - `Rate:double`
    - `Date:datetime?`
    - `ExpirationDate:datetime?`
    - `CustomerRef:int`
    - `AddressRef:int?`
    - `SaleTypeRef:int`
    - `DiscountOnCustomer:double`
    - `Price:double`
    - `Discount:double`
    - `Tax:double`
    - `Duty:double`
    - `Addition:double`
    - `Items:QuotationItem_New[]` (همان فیلدهای `QuotationItem` به‌صورت ورودی)
  - خروجی: هدر پیش‌فاکتور با فیلدهای بخش لیست.

- ثبت گروهی پیش‌فاکتورها: `POST /v1/api/Quotations/Batch/`
  - ورودی: `Quotation_Batch[]` (همان اسکیمای `Quotation_New`)
  - خروجی: `Quotation_Batch_Result[]` با فیلدهای:
    - `ID, GUID, Number, Date, Closed, CurrencyRef, CustomerRef, AddressRef, SaleTypeRef, DiscountOnCustomer, Price, Discount, Tax, Duty, Addition, NetPrice, Description, ExpirationDate`

- خاتمه / بازگشت از خاتمه / حذف (تکی و گروهی):
  - `POST /v1/api/Quotations/{quotationID}/Close/`
  - `POST /v1/api/Quotations/{quotationID}/UnClose/`
  - `POST /v1/api/Quotations/Close/Batch`
  - `POST /v1/api/Quotations/UnClose/Batch`
  - `DELETE /v1/api/Quotations/{id}`
  - `POST /v1/api/Quotations/Delete/Batch`
  - ورودی Batchها: `int[]` (آرایه‌ای از شناسه پیش‌فاکتور)
  - خروجی Batchها: `Batch_Result[]`:
    - `StatusCode:int` (۲۰۱، ۴۰۰، ۵۰۰ و ...)
    - `Result:string?`
    - `Error:string?`

### Invoices (فاکتور فروش)

- لیست فاکتورها: `GET /v1/api/Invoices/`
  - خروجی: `Invoice[]` (بدون اقلام):
    - `InvoiceID:int`
    - `OrderRef:int?`
    - `QuotationRef:int?`
    - `Number:int`
    - `Date:datetime`
    - `CustomerRef:int`
    - `CurrencyRef:int`
    - `Rate:double`
    - `SaleTypeRef:int`
    - `AddressRef:int?`
    - `Price:double?`
    - `Tax:double?`
    - `Duty:double?`
    - `Discount:double?`
    - `Addition:double?`
    - `NetPrice:double?`

- دریافت فاکتور: `GET /v1/api/Invoices/{id}`
  - خروجی: هدر بالا + `InvoiceItems:InvoiceItem[]`
  - `InvoiceItem`:
    - `InvoiceItemID:int`
    - `ItemRef:int`
    - `TracingRef:int?`
    - `TracingTitle:string?`
    - `Quantity:double`
    - `SecondaryQuantity:double?`
    - `Fee:double`
    - `Price:double`
    - `Discount:double`
    - `Tax:double?`
    - `Duty:double?`
    - `Addition:double?`
    - `NetPrice:double`
    - `DiscountInvoiceItemRef:int?`
    - `ProductPackRef:int?`

- ثبت فاکتور: `POST /v1/api/Invoices/`
  - ورودی: `Invoice_New`
    - `GUID:string`
    - `CurrencyRef:int`
    - `CustomerRef:int`
    - `AddressRef:int?`
    - `SaleTypeRef:int`
    - `DiscountOnCustomer:double`
    - `Price:double`
    - `Discount:double`
    - `Tax:double`
    - `Duty:double`
    - `Addition:double`
    - `Items:InvoiceItem_New[]` (حداقل شامل `ItemRef, Quantity, UnitPrice, Discount`)
  - خروجی: هدر `Invoice` (بدون اقلام).

- ثبت گروهی فاکتورها: `POST /v1/api/Invoices/Batch/`
  - ورودی: `Invoice_Batch[]` (همان ورودی ثبت فاکتور)
  - خروجی: `Invoice_Batch_Result[]`:
    - `StatusCode:int`
    - `Result:Invoice?` (همان هدر فاکتور)
    - `Error:string?`

- ثبت فاکتور بر مبنای پیش‌فاکتور: `POST /v1/api/Invoices/BasedOnQuotation/`
  - ورودی: `{ "QuatationID": int }` (املای قرارداد سپیدار همین است)
  - خروجی: یک `Invoice` کامل همراه با `InvoiceItems`.

### Receipts (رسید دریافت)

- ثبت رسید بر مبنای فاکتور: `POST /v1/api/Receipts/BasedOnInvoice/`
  - ورودی:
    - `Guid:string` (کلید یکتا جهت جلوگیری از ثبت تکراری)
    - `Date:datetime`
    - `Description:string?`
    - `Discount:double` (تخفیف نقدی)
    - `InvoiceID:int`
    - `Draft:Draft[]`
      - `Draft.Date:datetime`
      - `Draft.Description:string?`
      - `Draft.Number:string`
      - `Draft.BankAccountID:int`
      - `Draft.Amount:decimal`
  - خروجی:

- ثبت رسید مستقل دریافت: `POST /v1/api/Receipts/`
  - ورودی:
    - `Guid:string` (کلید یکتا جهت جلوگیری از ثبت تکراری)
    - `Date:datetime`
    - `Description:string?`
    - `Discount:double`
    - `CustomerRef:int`
    - `Draft:Draft[]`
      - `Draft.Date:datetime`
      - `Draft.Description:string?`
      - `Draft.Number:string`
      - `Draft.BankAccountID:int`
      - `Draft.Amount:decimal`
  - خروجی:
    - `ReceiptID:int`
    - `Guid:string`

### مدل خطا در سپیدار

- بدنه خطا (در بسیاری از اندپوینت‌ها):
  - `Error`:
    - `Type:int` (۰: خطای بیزنسی، ۱: خطای برنامه)
    - `Message:string` (متن خطا)
- کدهای متداول (طبق PDF):
  - `400`: خطای ورودی / خطای بیزنسی (مثلاً کالای نامعتبر، تخفیف نامعتبر، سند بدون شناسه و ...)
  - `401`: خطای توکن یا عدم دسترسی
  - `403`: منبع درخواست شده قابل دسترسی نیست
  - `404`: موجودیت مورد نظر یافت نشد
  - `412`: عدم تطابق نسخه دستگاه و سپیدار
  - `500`: خطای داخلی سرور

موقع استفاده از این گیت‌وی در سرویس‌های داخلی (مثل Order/Invoice/Payment) باید این ساختار خطا مبنا قرار بگیرد تا نگاشت مناسبی به `BadRequestException`، `NotFoundException`، `UnauthorizedException` و `ExternalServiceException` انجام شود.

## کانفیگ
- `SepidarGateway/SepidarGateway.Api/appsettings.json`
  - `Sepidar:RegisterDevice:Endpoint`: مسیر رجیستر دستگاه روی سپیدار (پیش‌فرض `/api/Devices/Register`)
  - `Sepidar:RegisterDevice:IntegrationIdLength`: طول IntegrationID (پیش‌فرض `4`)
  - `Sepidar:UsersLogin:Endpoint`: مسیر لاگین کاربران روی سپیدار (پیش‌فرض `/api/users/login`)
  - `Sepidar:GenerationVersion`: نسخه Generation سپیدار (پیش‌فرض `112`)
  - `Cache:DefaultProvider`: پیش‌فرض `Redis`
  - `HttpClientRest`: تنظیمات timeout و retry برای اتصال به سپیدار
  - `Jwt`: مقادیر non-sensitive مربوط به `Issuer` و `Audience`
  - `Swagger`: fallback غیرحساس برای UI و Security و Documents
- `SepidarGateway/SepidarGateway.Api/.env`
  - `ASPNETCORE_ENVIRONMENT`
  - `ASPNETCORE_URLS`
  - `CONSUL_HTTP_ADDR`
  - `CONSUL_HTTP_TOKEN`
  - `CONFIG_CENTER_PREFIX` (با suffix سرویس: `.../sepidar-gateway`)
  - `VAULT_ADDR`
  - `VAULT_TOKEN`
  - `SECRET_STORE_PATH` (با suffix سرویس: `.../sepidar-gateway`)
  - `SEPIDAR_GATEWAY_APP_VERSION`: نسخه سرویس

کلیدهای `LOGIN_USERNAME`، `LOGIN_PASSWORD`، `JWT_SECRET` و `CACHE_ENCRYPTION_KEY` باید از Vault تامین شوند و نباید در `.env` محلی hardcode شوند.

## وابستگی‌ها
- کش و رمزنگاری:
  - `shared/CacheService` (CacheExtension) با Provider پیش‌فرض Redis
- HTTP Upstream:
  - `shared/HttpClientRestExtension` برای فراخوانی REST سپیدار (timeout + retry)
- منطق سپیدار (رجیستر/لاگین/رمزنگاری):
  - `shared/SepidarExtension` (`ISepidarClient` و سرویس‌های مرتبط)
- لاگینگ، خطا، سواگر:
  - `shared/Logging`, `shared/ErrorHandling`, `shared/Swagger`

## اجرا
- لوکال:
  ```bash
  cd SepidarGateway/SepidarGateway.Api
  dotnet run
  ```
  - وضعیت سرویس: `http://localhost:5090/`
  - Swagger: `http://localhost:5090/swagger`
- Docker Compose:
  - سرویس در ریشه مونو‌ریپو در `docker-compose.yml` اضافه شده است:
    - سرویس: `sepidar-gateway` روی شبکه `online-shop`
    - دستور نمونه:
      ```bash
      docker compose up --build
      ```
# Test CI/CD

# Testing CI/CD with Runner fix
# CI/CD Pipeline Test - Sat Jan 31 12:09:42 +0330 2026
# Test 1769848984
# Debug test 1769849455
# Password debug 1769849755
# Insecure registry test 1769850032
# Alpine SSH image test 1769857733
# Test DOCKER_AUTH_CONFIG 1769858670
# Test with Runner auth 1769860634
# Test with correct auth 1769861670
# alpine:ssh pulled 1769862517
# Test unprotected SSH key 1769864107
# Network Migration - Sun Feb  1 23:41:57 +0330 2026
# Pipeline Trigger - 2026-02-02

<!-- OPS_BASELINE_2026_02_17_EN -->
## Operations Baseline (2026-02-17)

- Docker restart policy is standardized to `restart: always` in service compose files.
- Service limits are controlled in compose (`deploy.resources.limits`) and must stay aligned with production behavior.
- For production maintenance and cleanup, use `scripts/cleaner/remote-cleaner.sh` from local to run commands on the server.
- Recommended periodic check:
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
- 2026-04-09: مهاجرت runtime سرویس SepidarGateway به ConfigLoader/Consul/Vault و الگوی شش متغیر مشترک CI تکمیل شد.
- 2026-02-17: تکمیل ساختاری سکشن‌های استاندارد طبق حاکمیت مستندسازی.

## Ownership
- Owner: Platform Engineering
