# نگهداشت نسخه‌های ایمیج داخلی روی Nexus

[English](./README.md) | [فارسی](./README.fa.md)

## Purpose

این اسکریپت فقط آخرین نسخه‌های معنایی (Semantic Version) ایمیج‌های داخلی را روی رجیستری Docker در Nexus نگه می‌دارد و بقیه نسخه‌های قدیمی را حذف می‌کند.

جریان اجرا دو مرحله‌ای است:

1. ابتدا گزارش قبل از حذف را برای هر ایمیج تولید می‌کند (لیست نگه‌داشت/حذف).
2. بعد از تایید کاربر حذف را انجام می‌دهد و سپس گزارش نهایی اجرا را نمایش می‌دهد.

## Scope

- ایمیج‌های داخلی سرویس‌ها در Nexus Docker Registry
- تگ‌های نسخه‌ای مانند `1.2.3`، `v1.2.3`، `1.2.3-rc.1`
- اجرای امن با حالت پیش‌نمایش (`--dry-run`)

## Prerequisites

- `bash` (ترجیحاً 4 به بالا)
- `curl`
- `jq`
- دسترسی شبکه به Nexus Docker Registry
- دسترسی حذف در Nexus (در صورت فعال بودن احراز هویت)

## Configuration

اسکریپت هم از طریق فلگ و هم از طریق متغیر محیطی پیکربندی می‌شود.

| متغیر                | توضیح                                     | پیش‌فرض                       |
| -------------------- | ----------------------------------------- | ----------------------------- |
| `NEXUS_BASE_URL`     | آدرس پایه Nexus (API/UI)                  | `http://nexus.example.invalid:8081` |
| `NEXUS_REGISTRY_URL` | آدرس رجیستری Docker در Nexus              | `http://nexus.example.invalid:8083`    |
| `NEXUS_REPOSITORY`   | نام ریپازیتوری در Nexus (اطلاعاتی)        | `docker-hosted`               |
| `KEEP_COUNT`         | تعداد نسخه‌های آخر که باید نگه داشته شوند | `2`                           |
| `IMAGES_CSV`         | لیست ایمیج‌ها به‌صورت comma-separated     | لیست داخلی سرویس‌ها           |
| `NEXUS_USERNAME`     | نام کاربری Nexus (اختیاری)                | unset                         |
| `NEXUS_PASSWORD`     | رمز Nexus (اختیاری)                       | unset                         |

| متغیر | توضیح | پیش‌فرض |
|---|---|---|
| `NEXUS_BASE_URL` | آدرس پایه Nexus (API/UI) | `http://nexus.example.invalid:8081` |
| `NEXUS_REGISTRY_URL` | آدرس رجیستری Docker در Nexus | `http://nexus.example.invalid:8083` |
| `NEXUS_REPOSITORY` | نام ریپازیتوری در Nexus (اطلاعاتی) | `docker-hosted` |
| `KEEP_COUNT` | تعداد نسخه‌های آخر که باید نگه داشته شوند | `2` |
| `IMAGES_CSV` | لیست ایمیج‌ها به‌صورت comma-separated | لیست داخلی سرویس‌ها |
| `NEXUS_USERNAME` | نام کاربری Nexus (الزامی) | unset |
| `NEXUS_PASSWORD` | رمز Nexus (الزامی) | unset |

لیست پیش‌فرض ایمیج‌های داخلی:

- `identity-service`
- `otp-service`
- `notification-service`
- `customer-service`
- `catalog-service`
- `basket-service`
- `order-service`
- `invoice-service`
- `payment-service`
- `gateway`
- `sepidar-gateway`

## Run / Usage

```bash
cd scripts/nexus-image-retention
chmod +x nexus-image-retention.sh
```

فقط پیش‌نمایش:

```bash
./nexus-image-retention.sh --dry-run
```

نگه داشتن آخرین ۲ نسخه برای همه ایمیج‌های داخلی:

```bash
NEXUS_USERNAME=admin NEXUS_PASSWORD="$NEXUS_PASSWORD" \
./nexus-image-retention.sh --all-internal -y
```

اجرا برای چند ایمیج خاص:

```bash
./nexus-image-retention.sh \
  --images "basket-service,order-service,payment-service" \
  --keep 2 \
  --dry-run
```

راهنما:

```bash
./nexus-image-retention.sh --help
```

## CLI Options

| گزینه                  | توضیح                                   |
| ---------------------- | --------------------------------------- |
| `--nexus-base-url URL` | تنظیم آدرس پایه Nexus                   |
| `--registry-url URL`   | تنظیم آدرس رجیستری Docker               |
| `--repository NAME`    | تنظیم نام ریپازیتوری                    |
| `--keep N`             | نگه داشتن N نسخه آخر                    |
| `--images CSV`         | لیست ایمیج‌ها با کاما                   |
| `--all-internal`       | استفاده از لیست پیش‌فرض سرویس‌های داخلی |
| `--skip-confirm`       | رد کردن تایید نهایی حذف                 |
| `-y, --yes`            | حالت بدون پرسش                          |
| `-d, --dry-run`        | حالت پیش‌نمایش (بدون حذف)               |
| `-v, --verbose`        | خروجی جزئیات بیشتر                      |
| `-h, --help`           | نمایش راهنما                            |

## Validation / Verification

- ابتدا با `--dry-run` اجرا کنید و بررسی کنید:
  - لیست keep درست باشد،
  - لیست delete درست باشد،
  - تگ‌های غیرنسخه‌ای حذف نشوند.
- بررسی کنید گزارش قبل از حذف شامل این موارد باشد:
  - لیست تگ‌های نگه‌داشت برای هر ایمیج،
  - لیست کاندید حذف برای هر ایمیج،
  - تعداد کل کاندیدهای حذف.
- بررسی کنید گزارش بعد از اجرا شامل این موارد باشد:
  - تگ‌های حذف‌شده،
  - تگ‌های حذف‌نشده به همراه دلیل (مثل dry-run یا digest-not-found)،
  - لیست تگ‌های نسخه‌ای که بعد از اجرا هنوز موجود هستند.
- سپس بدون `--dry-run` اجرای واقعی را انجام دهید.

## Troubleshooting

- خطای `401` یا `403`:
  - `NEXUS_USERNAME` / `NEXUS_PASSWORD` را بررسی کنید،
  - سطح دسترسی حذف را بررسی کنید.
- خطای `404` هنگام حذف:
  - وجود تگ/ایمیج را بررسی کنید،
  - URL رجیستری و مسیر ریپازیتوری را چک کنید.
- خطای `manifest digest not found`:
  - با `--verbose` دوباره اجرا کنید،
  - مطمئن شوید تگ به manifest استاندارد اشاره می‌کند.

## Change Log

- 2026-02-24:
  - افزودن `nexus-image-retention.sh` برای نگهداری فقط آخرین نسخه‌های معنایی ایمیج سرویس‌های داخلی.
  - افزودن حالت `dry-run` و جریان تایید امن قبل از حذف.
  - افزودن گزارش صریح قبل از حذف و گزارش نهایی بعد از اجرا برای رهگیری دقیق نتیجه حذف.

## Ownership

- Owner: Platform Engineering
