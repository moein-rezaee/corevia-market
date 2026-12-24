[English](./README.md)

# 📱 اسکریپت ثبت دیوایس

این اسکریپت شماره‌سریال دیوایس را در Sepidar Gateway برای پلتفرم فروشگاهی NikPlus ثبت می‌کند.

## Purpose

راهنمای اجرایی و مرجع تنظیمات ثبت شماره‌سریال دیوایس در Sepidar Gateway.

## Scope

این سند احراز هویت، اجرای remote، ثبت دیوایس، cache، خروجی و رفع خطاهای `register.sh` را پوشش می‌دهد.

## Configuration

اسکریپت از مقدارهای پیش‌فرض مستندشده در ادامه استفاده می‌کند و امکان override اطلاعات SSH با متغیرهای محیطی را دارد. مقدارهای حساس runtime را از طریق خط فرمان یا محیط runtime تأمین کنید.

## Run / Usage

`register.sh` را با شماره‌سریال به‌عنوان اولین آرگومان و سپس روش احراز هویت و گزینه‌های اتصال اجرا کنید. بخش‌های [شروع سریع](#شروع-سریع) و [دستورهای پرکاربرد](#دستورهای-پرکاربرد) را ببینید.

## شروع سریع

کد رجیستر دیوایس باید به‌عنوان اولین آرگومان positional به اسکریپت داده شود و حداقل سه کاراکتر داشته باشد:

```bash
./register.sh <device_serial> -P <superadmin_phone>
```

مثال:

```bash
./register.sh ABC123456 -P 09123456789
```

این دستور به `198.51.100.155:5090` متصل می‌شود، از طریق `verify-user` یک JWT می‌گیرد و شماره‌سریال را برای Sepidar Gateway ارسال می‌کند.

> حساب احراز هویت باید نقش **SuperAdmin** داشته باشد.

## Prerequisites

- نصب بودن `bash` و `curl`
- نصب بودن `jq` (اختیاری؛ برای پردازش JSON استفاده می‌شود)
- وجود و قابل‌اجرا بودن `verify-user/verify.sh` و وابستگی‌های آن هنگام استفاده از `-P`
- دسترسی SSH به سرور، در صورتی که سرور local نباشد
- یکی از JWT، فایل توکن یا شماره‌تلفن یک کاربر SuperAdmin

در صورت نیاز، اسکریپت را executable کنید:

```bash
chmod +x register.sh
```

## روش‌های احراز هویت

یکی از روش‌های زیر را انتخاب کنید. شماره‌سریال همیشه باید جداگانه و به‌عنوان اولین آرگومان داده شود.

### شماره‌تلفن (`-P` یا `--phone`)

اسکریپت `../verify-user/verify.sh` را اجرا می‌کند و یک توکن تازه می‌گیرد:

```bash
./register.sh ABC123456 -P 09123456789
```

اگر هیچ گزینه توکنی (`-t` یا `-f`) داده نشود، اسکریپت از شماره پیش‌فرض داخلی `09150501658` استفاده می‌کند. برای اجرای شفاف و قابل‌ردگیری، بهتر است `-P` را صریحاً بدهید یا از `-t`/`-f` استفاده کنید.

### JWT موجود (`-t` یا `--token`)

```bash
./register.sh ABC123456 -t "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9..."
```

### فایل JSON توکن (`-f` یا `--token-file`)

فایل باید یک property با نام `accessToken` داشته باشد؛ مانند فایل JSON تولیدشده توسط `verify-user`:

```bash
./register.sh ABC123456 -f /tmp/nikplus_token_09123456789.json
```

## گزینه‌ها

| گزینه | توضیح | مقدار پیش‌فرض |
|---|---|---|
| `<device_serial>` | شماره‌سریال دیوایس؛ اولین آرگومان positional و حداقل ۳ کاراکتر | الزامی |
| `-t, --token <jwt>` | JWT دسترسی کاربر SuperAdmin | - |
| `-P, --phone <phone>` | شماره‌تلفنی که `verify-user` استفاده می‌کند | `09150501658` |
| `-f, --token-file <path>` | فایل JSON شامل `accessToken` | - |
| `-s, --server <address>` | آدرس سرور Sepidar | `198.51.100.155` |
| `-p, --port <port>` | پورت Sepidar Gateway | `5090` |
| `-u, --ssh-user <user>` | کاربر SSH برای اجرای remote | `leader` |
| `-i, --identity-file <path>` | مسیر کلید خصوصی SSH | `$HOME/.ssh/ar-online-shop-privatekey.pem` |
| `-w, --ssh-password <password>` | رمز SSH در صورت استفاده نکردن از کلید | - |
| `--force` | نادیده گرفتن نتیجه cache‌شده و اجرای دوباره رجیستر | `false` |
| `-j, --json` | چاپ خروجی خام JSON | `false` |
| `-v, --verbose` | نمایش جزئیات درخواست و پاسخ | `false` |
| `-h, --help` | نمایش راهنمای دستور | - |

کاربر، کلید و رمز SSH را می‌توان با متغیرهای `REGISTER_DEVICE_SSH_USER`، `REGISTER_DEVICE_SSH_KEY` و `REGISTER_DEVICE_SSH_PASSWORD` نیز تنظیم کرد (همچنین متغیرهای deployment/SSH متناظر که اسکریپت پشتیبانی می‌کند).

## دستورهای پرکاربرد

```bash
# روش پیشنهادی: دریافت توکن تازه با شماره‌تلفن SuperAdmin
./register.sh ABC123456 -P 09123456789

# ثبت با JWT موجود
./register.sh ABC123456 -t "$SUPERADMIN_JWT"

# ثبت با فایل توکن و خروجی قابل‌پردازش برای ماشین
./register.sh ABC123456 -f /tmp/nikplus_token_09123456789.json --json

# اجرای دوباره برای سریالی که نتیجه cache دارد
./register.sh ABC123456 -P 09123456789 --force

# استفاده از سرور و پورت سفارشی
./register.sh ABC123456 -P 09123456789 -s 192.0.2.100 -p 5090
```

## روند اجرا

1. از JWT یا فایل توکن داده‌شده استفاده می‌کند؛ در غیر این صورت با شماره‌تلفن انتخاب‌شده `verify-user` را اجرا می‌کند.
2. اتصال به Sepidar Gateway را بررسی می‌کند.
3. درخواست زیر را ارسال می‌کند:

   ```http
   POST http://<server>:<port>/gateway/v1/api/Devices/Register
   Authorization: Bearer <superadmin-jwt>
   Content-Type: application/json

   {"serial":"<device_serial>"}
   ```

4. پاسخ Sepidar را چاپ می‌کند و در ثبت موفق، آن را در `/tmp/sepidar_device_<serial>.json` ذخیره می‌کند.

## Cache و اجرای تکراری

- پاسخ‌های موفق در `/tmp/sepidar_device_<serial>.json` ذخیره می‌شوند.
- اجرای بعدی برای همان سریال، پاسخ cache‌شده را برمی‌گرداند و endpoint ثبت را دوباره صدا نمی‌زند.
- برای عبور از cache و ارسال دوباره درخواست، از `--force` استفاده کنید.
- پاسخ HTTP 400 با کد `10008101` یا پیام معادل «از قبل رجیستر شده»، به‌عنوان موفقیت idempotent در نظر گرفته و cache می‌شود.

## خروجی

در حالت معمول، سرور، سریال، وضعیت ثبت، توکن Sepidar (در صورت وجود) و مسیر فایل cache نمایش داده می‌شود.

برای استفاده در اسکریپت‌ها و اتوماسیون از `--json` استفاده کنید:

```bash
./register.sh ABC123456 -P 09123456789 --json > registration.json
```

در حالت JSON، پاسخ خام upstream در موفقیت چاپ می‌شود. در خطا، پاسخ خطا چاپ شده و برنامه با status غیرصفر خارج می‌شود.

## Troubleshooting

| خطا | علت | راه‌حل |
|---|---|---|
| `Device serial is required` | در حالت JSON سریالی داده نشده است | سریال را به‌عنوان اولین آرگومان بدهید |
| `Device serial must be at least 3 characters` | سریال کوتاه است | شماره‌سریال کامل را وارد کنید |
| `Authentication required` | توکن قابل‌استفاده پیدا نشده است | از `-t`، `-f` یا `-P` صریح استفاده کنید |
| `401 Unauthorized` | JWT نامعتبر یا منقضی شده است | با `-P` توکن تازه بگیرید |
| `403 Forbidden` | حساب دسترسی لازم را ندارد | از حساب SuperAdmin استفاده کنید |
| `Cannot connect to SepidarGateway server` | مشکل اتصال سرور یا SSH | `-s`، `-p`، اطلاعات SSH و سلامت سرویس را بررسی کنید |
| `verify-user script not found or not executable` | وابستگی ورود خودکار در دسترس نیست | مسیر `../verify-user/verify.sh` و executable بودن آن را بررسی کنید |

## زنجیره وابستگی

```text
otp-reader/read.sh
        ↓
verify-user/verify.sh
        ↓
device-register/register.sh
```

## Validation / Verification

```bash
bash -n register.sh
../../scripts/docs/audit.sh
```

## Change Log

- 2026-05-01: idempotency در `register.sh` اصلاح شد؛ پاسخ موفق در حالت معمولی و `--json` cache می‌شود و پاسخ upstream با کد `10008101` به‌عنوان موفقیت cache‌شده مدیریت می‌شود.
- 2026-04-29: هاست پیش‌فرض Sepidar Gateway به `198.51.100.155` تغییر کرد تا ثبت دیوایس به سرور runtime زنده متصل شود.
- 2026-02-17: بخش‌های استاندارد با اتوماسیون حاکمیت مستندات یکسان‌سازی شدند.

## Ownership

- مالک: Platform Engineering

## مجوز

MIT License - برای جزئیات به [LICENSE](.../LICENSE) مراجعه کنید.
