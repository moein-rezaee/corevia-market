# Basket Service (سرویس سبد خرید)

[English](./README.md) | [فارسی](./README.fa.md)

این سرویس مالک «سبد خرید» کاربر جاری است و فقط در دیتابیس خودش داده نگه می‌دارد؛ با سپیدار هیچ ارتباط مستقیمی ندارد.

## مفاهیم اصلی

- **Order داخلی چیست و چه فرقی با Order واقعی دارد؟**
  - `Order داخلی` سفارش داخلی مونو‌ریپو است که از روی سبد (Basket) ساخته می‌شود و در دیتابیس سرویس Order نگه‌داری می‌شود. این موجودیت فقط در دنیای آنلاین‌شاپ معنا دارد و هیچ رکوردی در سپیدار ندارد.
  - `Order` / `Quotation` سپیدار سند ERP است که *بعد از* نهایی‌شدن خرید و طبق قوانین بیزینسی، از روی `Order داخلی` ساخته می‌شود؛ شناسه‌های آن (مثل `OrderRef`, `QuotationRef`) فقط به‌عنوان فیلدهای provider در دامنه نگه‌داری می‌شوند و هرگز در APIهای عمومی نمایش داده نمی‌شوند.

## مسئولیت‌های اصلی

- مدیریت سبد کاربر لاگین‌شده از طریق `/v1/api/Me/Basket`
- اضافه/حذف/ویرایش آیتم‌های سبد
- نگه‌داشتن آدرس، روش ارسال و روش پرداخت انتخاب‌شده قبل از Checkout
- محاسبه و برگرداندن مجموع قیمت، تخفیف، مالیات، هزینه ارسال، واحد پول و وضعیت مهمان بودن سبد
- عدم ارتباط مستقیم با Sepidar؛ استعلام قیمت/موجودی فقط از `CatalogService` انجام می‌شود
- اعتبارسنجی موجودی، قیمت، مالکیت آدرس، و محدودیت‌های سبد در هنگام Checkout

---

## ویژگی‌ها و قابلیت‌های پیاده‌سازی شده

### ✅ مدیریت سبد خرید
- ✅ **افزودن آیتم به سبد** (`POST /v1/api/Me/Basket/Items`)
  - دریافت اطلاعات محصول از CatalogService
  - محاسبه قیمت و مالیات بر اساس TaxRate
  - استخراج تصویر محصول (ImageUrl) از Media
  - ذخیره snapshot محصول (ProductSnapshot)
  - بررسی حداکثر تعداد مجاز (MaxQuantity)
  - **مدل Set Quantity** برای آیتم‌های مشابه (ItemId، SaleTypeId، UnitId):
    - اگر `Quantity > 0` باشد، تعداد نهایی دقیقاً همان مقدار ذخیره می‌شود (جمع‌زدنی نیست)
    - اگر `Quantity = 0` باشد، آیتم حذف می‌شود

- ✅ **ویرایش آیتم سبد** (`PUT /v1/api/Me/Basket/Items/{id}`)
  - تغییر تعداد (Quantity)
  - اعمال محدودیت MaxQuantity
  - محاسبه مجدد قیمت‌ها

- ✅ **حذف آیتم از سبد** (`DELETE /v1/api/Me/Basket/Items/{id}`)
  - حذف آیتم و محاسبه مجدد کل سبد

- ✅ **پاکسازی کل سبد** (`DELETE /v1/api/Me/Basket`)
  - حذف تمام آیتم‌ها

- ✅ **مشاهده سبد جاری** (`GET /v1/api/Me/Basket`)
  - نمایش تمام آیتم‌ها با جزئیات کامل
  - محاسبه خودکار TotalPrice، DiscountAmount، TaxAmount، ShippingCost

### ✅ محاسبات و قیمت‌گذاری
- ✅ **محاسبه قیمت کل** - مجموع NetPrice تمام آیتم‌ها
- ✅ **محاسبه تخفیف** - بر اساس DiscountPercent هر آیتم (فعلاً null)
- ✅ **محاسبه مالیات** - بر اساس TaxRate از CatalogService
- ✅ **هزینه ارسال** - فعلاً صفر (آینده: بر اساس DeliveryMethod)
- ✅ **پشتیبانی چند ارز** - فیلد Currency (پیش‌فرض: IRR)

### ✅ اعتبارسنجی و قیدهای تجاری
- ✅ **چک موجودی** - CheckAvailability از CatalogService در Checkout
- ✅ **حداکثر تعداد** - بررسی MaxQuantity (فعلاً از CatalogService دریافت نمی‌شود)
- ✅ **محدودیت‌های سبد**
  - حداکثر تعداد آیتم: از `BasketLimits:MaxItems` (پیش‌فرض فعلی در `appsettings.json`: 2000)
  - حداکثر مجموع قیمت: 10,000,000,000 ریال (1,000,000,000 تومان)
  - قرارداد runtime متمرکز: این limitهای غیرحساس باید در Consul با کلیدهای `basket-limits/max-items` و `basket-limits/max-total-price` نگه‌داری شوند و نباید در `.env` یا Vault باشند.
- ✅ **جلوگیری از checkout مهمان** - IsGuest باید false باشد

### ⚡️ بهینه‌سازی عملکرد (Cache)
برای کاهش کندی در Add/Merge/Synchronize (به‌خصوص هنگام کلیک‌های سریع یا merge سبد بزرگ)، سرویس می‌تواند نتایج Catalog را با TTL کوتاه کش کند:
- `GetProductAsync` با TTL چند دقیقه
- `ResolvePricesAsync` با TTL کوتاه (مثلاً ۳۰ ثانیه) + negative cache کوتاه
- `CheckAvailabilityAsync` با TTL خیلی کوتاه (مثلاً ۲ ثانیه)

پیکربندی:
- `CatalogCache:*` در `BasketService/BasketService.Api/appsettings.json`
- Provider کش (اختیاری):
  - پیش‌فرض: `Memory`
  - برای Redis: `Cache:DefaultProvider=Redis` و تنظیم `Cache:Providers:Redis` یا envهای `REDIS_HOST/REDIS_PORT/REDIS_USERNAME/REDIS_PASSWORD`

### ✅ آدرس، ارسال و پرداخت
- ✅ **انتخاب آدرس ارسال** (`PUT /v1/api/Me/Basket/Address`)
  - اعتبارسنجی مالکیت آدرس از CustomerService
- ✅ **انتخاب روش ارسال** (`PUT /v1/api/Me/Basket/DeliveryMethod`)
  - ذخیره DeliveryMethodId
- ✅ **انتخاب روش پرداخت** (`PUT /v1/api/Me/Basket/PaymentMethod`)
  - ذخیره PaymentMethod (پرداخت در فروشگاه، پس‌کرایه)
- ✅ **تعارض قطعی در mutation همزمان**
  - اگر mutation دیگری (مثل checkout) لاک کاربر را نگه داشته باشد، مسیرهای آدرس/ارسال/پرداخت به‌جای خطای کنترل‌نشده `500`، خطای `409` با کد `BasketMutationInProgress` برمی‌گردانند.
- ✅ **بازیابی قفل قدیمی checkout**
  - قفل قدیمی‌تر از پنج دقیقه در اولین checkout یا نوشتن سبد به‌صورت اتمیک آزاد می‌شود. قفل تازه با `409 BasketMutationInProgress` محافظت می‌شود و timestamp آن با نوشتن‌های دیگر تغییر نمی‌کند.

### ✅ Checkout و سفارش
- ✅ **Checkout** (`POST /v1/api/Me/Basket/Checkout`)
  - بررسی وضعیت فعال بودن سبد
  - بررسی خالی نبودن سبد
  - اعتبارسنجی آدرس، روش ارسال و پرداخت
  - ریسالو کردن CustomerId از CustomerService بر اساس claim شماره موبایل قبل از ساخت سفارش
  - **🆕 Qty & Price Sync**: bulk validation از CatalogService (CheckoutValidate)
  - ریسالو کردن CurrencyId از CatalogService ResolvePrices (نیازمند SaleTypeId یکسان)
  - استفاده از StockId برگشتی از CheckoutValidate (اولین انبار فعال) برای ساخت Order
  - بررسی موجودی + sync قیمت‌ها و مالیات قبل از order
  - قفل کردن سبد (Status: Locked)
  - ایجاد سفارش در OrderService
  - تغییر وضعیت به CheckedOut
  - ایجاد سبد جدید برای کاربر (basket cleanup)
  - Rollback در صورت شکست

### ✅ سبد میهمان (Guest Basket)
- ✅ **Merge Guest Basket** (`POST /v1/api/Me/Basket/Merge`)
  - ادغام سبد میهمان با سبد کاربر پس از لاگین
  - اعتبارسنجی تمام آیتم‌های میهمان
  - چک موجودی و قیمت
  - **Policy مرج idempotent (retry-safe)**: برای آیتم تکراری، تعداد نهایی `max(serverQty, guestQty)` می‌شود
  - Log کامل عملیات merge
  - پشتیبانی Multi-device (سمت سرور)
- ✅ **🆕 Guest Basket Expiration**
  - انقضای خودکار سبدهای میهمان (پیش‌فرض: 7 روز)
  - Config: `BasketExpiration:GuestBasketDaysValid`
  - Status: `Expired` (soft delete)
  - بررسی در GetCurrentBasket + ایجاد سبد جدید اگر منقضی شده

### ✅ روش‌های ارسال (Delivery Methods)
- ✅ **Enum + Metadata در appsettings** - نگهداری از طریق پیکربندی
- ✅ **IDeliveryMethodProvider** - Interface برای abstraction
- ✅ **LocalDeliveryMethodProvider** - خواندن از appsettings.json
- ✅ **Metadata**: PayInStore, CodPost (هر دو BaseCost=0)
- ✅ **آماده برای توسعه**: RemoteDeliveryMethodProvider برای اتصال به DeliveryService آینده
- ✅ **بدون redeploy**: تغییر metadata از طریق environment variables یا K8s ConfigMap

### ✅ مدیریت وضعیت
- ✅ **وضعیت‌های سبد**: Active، Locked، CheckedOut، **🆕 Expired**، Cancelled
- ✅ **تاریخچه**: CreatedAt، UpdatedAt

### ✅ حفاظت و امنیت
- ✅ **احراز هویت** - JWT از IdentityService
- ✅ **مالکیت سبد** - هر کاربر فقط سبد خودش را می‌بیند
- ✅ **مالکیت آدرس** - اعتبارسنجی از CustomerService

### ✅ Integrations
- ✅ **CatalogService** - GetProduct، ResolvePrices، CheckAvailability، **🆕 CheckoutValidate (StockId)**
- ✅ **OrderService** - CreateOrder
- ✅ **CustomerService** - ValidateAddressOwnership

---

## فلو کامل سبد خرید (گراف)

این گراف، فلو پیشنهادی و استاندارد برای `nik-plus` (Nuxt 3) + Gateway + BasketService را نشان می‌دهد.

قواعد کلیدی:
- هویت آیتم سبد **ترکیبی** است: `(ItemId, SaleTypeId, UnitId)`.
- Mutationها باید با مدل **Set Quantity** انجام شوند (جمع‌زدنی نیست):
  - `POST /Me/Basket/Items` تعداد نهایی را برای کلید ترکیبی ست می‌کند.
  - `Quantity = 0` معادل حذف آیتم است (اگر وجود داشته باشد).
- `POST /Me/Basket/Merge` فقط **یک‌بار بعد از لاگین** (guest → user) استفاده می‌شود؛ sync پس‌زمینه نباید merge باشد.
- Policy مرج idempotent است: برای آیتم تکراری `finalQty = max(serverQty, guestQty)`.
- اگر requestهای basket با `401` برگردند، کلاینت باید ابتدا refresh انجام دهد؛ اگر refresh شکست خورد، سبد لوکال به حالت guest degrade می‌شود (آیتم‌ها می‌مانند ولی شناسه‌های سروری پاک می‌شوند).

```mermaid
flowchart TD
  %% =========================
  %% Client / Nuxt
  %% =========================
  subgraph Browser["Browser (nik-plus UI)"]
    UI["Product Card / Product Detail / Cart Page"]
    CartStore["useCart() (state پایدار محلی)"]
    Pending["pending ops (coalesced per item key)"]
    Auth["useAuth() (access/refresh tokens)"]
    UX["Skeleton در cart page + pending indicator روی آیتم‌ها"]
  end

  subgraph Nuxt["Nuxt Server (/server/api/*)"]
    ApiBasket["/api/basket/* proxies"]
    ApiAuth["/api/auth/* proxies"]
  end

  subgraph Identity["IdentityService"]
    IdApi["/v1/api/Identity/*"]
  end

  subgraph Gateway["API Gateway (5280)"]
    GW["/v1/api/Me/Basket/*"]
  end

  %% =========================
  %% BasketService
  %% =========================
  subgraph BasketSvc["BasketService"]
    MeCtrl["MeController (Me/Basket)"]
    App["Application Handlers"]
    Repo["Postgres (basketdb)"]
  end

  subgraph Catalog["CatalogService"]
    CatalogApi["Validate/ResolvePrices/CheckoutValidate"]
  end

  subgraph Customer["CustomerService"]
    CustomerApi["Validate Address Ownership"]
  end

  subgraph Order["OrderService"]
    OrderApi["Create Order"]
  end

  UI --> CartStore --> Pending

  %% Guest flow
  Pending -->|"guest: add/inc/dec/remove\nفقط local"| CartStore

  %% Auth flow
  UI -->|"OTP login / refresh"| Auth --> ApiAuth --> IdApi

  %% Logged-in mutations (Set Quantity)
  UI -->|"افزودن / +/- / حذف"| Pending
  Pending -->|"POST/PUT/DELETE /api/basket/items* (Set Quantity)"| ApiBasket --> GW --> MeCtrl --> App
  App -->|"ولیدیشن محصول + resolve price\nفقط آیتم‌های درگیر"| CatalogApi
  App -->|"upsert by (ItemId,SaleTypeId,UnitId)\nqty==0 => remove"| Repo
  App --> MeCtrl --> GW --> ApiBasket --> CartStore

  %% 401 expiry behavior
  ApiBasket -->|"401 Unauthorized"| Auth
  Auth -->|"refresh ok"| ApiAuth
  Auth -->|"refresh failed => degrade to guest\n(clear server IDs)"| CartStore

  %% Login + one-time merge
  Auth -->|"لاگین موفق"| Pending
  Pending -->|"POST /api/basket/merge-guest (فقط یک‌بار)"| ApiBasket --> GW --> MeCtrl --> App
  App -->|"policy مرج: finalQty = max(serverQty, guestQty)"| Repo
  App -->|"resolve قیمت/محصول فقط در صورت نیاز"| CatalogApi

  %% Read/sync
  UX -->|"نمایش skeleton هنگام sync"| CartStore
  CartStore -->|"GET /api/basket (force sync در cart page)"| ApiBasket

  %% Checkout
  UI -->|"POST /api/basket/checkout"| ApiBasket --> GW --> MeCtrl --> App
  App -->|"CheckoutValidate (bulk qty/price/stock + StockId)"| CatalogApi
  App -->|"اعتبارسنجی آدرس انتخابی"| CustomerApi
  App -->|"ساخت Order"| OrderApi
  App -->|"lock + checkout basket + cleanup"| Repo
```

### نکات Retry و Idempotency
- برای کاربر لاگین‌شده، retry باید امن باشد:
  - به‌جای increment، همیشه **quantity نهایی** را ارسال کنید.
  - sync پس‌زمینه با merge انجام نشود.
- برای retry روی merge:
  - چون policy مرج `max` است، retry باعث افزایش اشتباه تعداد نمی‌شود.

### نکات Performance
- در مرج، اگر روی سرور همان آیتم با `Quantity >= guestQuantity` وجود داشته باشد، handler آن آیتم را **no-op** می‌کند تا callهای Catalog/Price بی‌خود انجام نشود.

## ⚠️ قابلیت‌های INACTIVE (آماده اما غیرفعال)

### 🔒 کوپن تخفیف
- 🔒 **ApplyCoupon** (`PUT /v1/api/Me/Basket/Coupon`) - **INACTIVE**
  - ساختار کامل پیاده شده اما غیرفعال
  - نیاز به سرویس CouponService برای فعال‌سازی
  - هم‌اکنون با خطای `NotImplementedFeatureException` پاسخ می‌دهد
  - در Checkout نیز کوپن رد می‌شود

**چرا inactive؟** سرویس CouponService هنوز پیاده‌سازی نشده است.

---

## 🚧 قابلیت‌های آینده (برنامه‌ریزی شده)

### 📋 لیست انتظار
1. **سرویس کوپن (CouponService)**
   - اعتبارسنجی کد کوپن
   - بررسی تاریخ انقضا، محدودیت استفاده، حداقل خرید
   - محاسبه تخفیف بر اساس قوانین کوپن
   - قوانین ترکیب چند کوپن

2. **محاسبه هزینه ارسال پیشرفته**
   - محاسبه بر اساس فاصله (Google Maps API)
   - محاسبه بر اساس وزن و حجم کل سبد
   - Time slot (انتخاب زمان ارسال)
   - Integration با API پست/باربری
   - Real-time tracking

3. **MaxQuantity و DiscountPercent از CatalogService**
   - افزودن فیلدهای MaxQuantity و DiscountPercent به ProductDto در CatalogService
   - Populate کردن این فیلدها در BasketItem

5. **سازگاری روش ارسال/پرداخت**
   - بررسی سازگاری DeliveryMethod با PaymentMethod
   - بررسی سازگاری با آدرس و محصولات

6. **Abandoned Cart Tracking**
   - ردیابی سبدهای رها شده
   - ارسال یادآوری برای بازاریابی

7. **Cache و Performance**
   - پیاده‌سازی CachedBasketRepository
   - Snapshot برای بازیابی سریع‌تر

8. **Basket History**
   - تاریخچه تغییرات سبد
   - بازیابی سبد قبلی

---

## ساختار فنی

- **تکنولوژی**: ASP.NET Core 9, Postgres (basketdb), JWT Auth
- **معماری**: Clean Architecture با CQRS
  - `BasketService.Api` - Controllers و Program.cs
  - `BasketService.Application` - Commands، Queries، Handlers، DTOs
  - `BasketService.Domain` - Entities، Ports (interfaces)
  - `BasketService.Infrastructure` - Repository، ExternalServices، DI
  - `BasketService.Infrastructure.Postgres` - DbContext، Migrations
- **راه‌اندازی دیتابیس**: DbInitializer در شروع سرویس دیتابیس و اسکیمای لازم را ایجاد می‌کند.

## پیکربندی

- **غیرحساس**: `BasketService/BasketService.Api/appsettings.json` (Swagger و Jwt)
- **محیطی**: `BasketService/BasketService.Api/.env`
  - `ASPNETCORE_URLS`
  - `POSTGRES_*` (اختیاری)
  - `JWT_SECRET`
  - `BASKET_APP_VERSION`
  - `CATALOG_BASE_URL`
  - `ORDER_BASE_URL`
  - `CUSTOMER_BASE_URL`

---

## نکات توسعه

1. **Coupon را فعال کردن**: ابتدا CouponService را پیاده کنید، سپس خط `throw new NotImplementedFeatureException` را حذف کرده و منطق واقعی را جایگزین کنید.
2. **Shipping Cost**: با پیاده‌سازی DeliveryService، محاسبه هزینه ارسال را در SetDeliveryMethod اضافه کنید.
3. **MaxQuantity**: فیلد را به CatalogService اضافه کرده و در AddBasketItem populate کنید.
4. **Guest Merge**: منطق merge را در کلاینت یا با endpoint مخصوص پیاده کنید.
5. **پایداری Mutation**: پاسخ موفق Add/Merge فقط وقتی مجاز است که تغییرات در دیتابیس تایید شده باشند؛ در غیر این صورت باید `409` با `BasketPersistenceConflict` یا `BasketMergePersistenceConflict` برگردد.

---

## API Endpoints

### کاربر جاری (Me)
- `GET /v1/api/Me/Basket` - مشاهده سبد
- `POST /v1/api/Me/Basket/Items` - افزودن آیتم
- `PUT /v1/api/Me/Basket/Items/{id}` - ویرایش آیتم
- `DELETE /v1/api/Me/Basket/Items/{id}` - حذف آیتم
- `DELETE /v1/api/Me/Basket` - پاکسازی سبد
- `PUT /v1/api/Me/Basket/Address` - انتخاب آدرس
- `PUT /v1/api/Me/Basket/DeliveryMethod` - انتخاب روش ارسال
- `PUT /v1/api/Me/Basket/PaymentMethod` - انتخاب روش پرداخت
- `PUT /v1/api/Me/Basket/Coupon` - اعمال کوپن (**INACTIVE**)
- `POST /v1/api/Me/Basket/Checkout` - نهایی کردن خرید
- `POST /v1/api/Me/Basket/Merge` - ادغام سبد میهمان

### مدیریت (Admin)
- `GET /v1/api/Basket/{id}` - مشاهده سبد مشخص
- `GET /v1/api/Basket/Paged` - لیست صفحه‌بندی سبدها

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
- 2026-02-17: تکمیل ساختاری سکشن‌های استاندارد طبق حاکمیت مستندسازی.

## Ownership
- Owner: Platform Engineering
