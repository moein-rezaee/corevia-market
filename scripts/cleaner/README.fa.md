# Cleaner و Monitor برای سرور OnlineShop

[English](./README.md) | [فارسی](./README.fa.md)

این ابزار برای پاکسازی امن Docker و مانیتورینگ سبک سلامت/منابع سرور طراحی شده است.

## قابلیت‌ها

- اجرای دستی پاکسازی (`once`)
- اجرای فقط مانیتورینگ (`monitor`)
- اجرای دوره‌ای در پس‌زمینه (`start`, `stop`, `status`)
- تشخیص خودکار اینکه الان در حال اجرا هست یا نه
- نمایش وضعیت و لاگ‌های اخیر
- قابلیت توقف سرویس دوره‌ای
- امکان پاکسازی کامل cacheهای unused مربوط به BuildKit
- امکان پاکسازی امن فایل‌های host مثل tmpهای build، لاگ‌های access/error مربوط به nginx، و cache بسته‌های apt
- پارامترهای اختیاری برای سناریوهای رایج

## فایل اسکریپت

- `cleaner.sh`
- `remote-cleaner.sh` (اجرا از لوکال، اجرای واقعی روی سرور)

## پیش‌نیازها

- سرور لینوکسی با Docker
- ابزارهای `bash`, `docker`, `df`, `free`, `awk`, `grep`, `sed`
- ابزارهای `find`, `du`, `rm`

## اجرا

```bash
chmod +x cleaner.sh
chmod +x remote-cleaner.sh

# یک سیکل کامل: مانیتور + کلین
./cleaner.sh once

# فقط مانیتور
./cleaner.sh monitor

# اجرای دوره‌ای (مثلا هر 30 دقیقه)
./cleaner.sh start --interval 1800

# وضعیت اجرا و لاگ‌های اخیر
./cleaner.sh status

# توقف اجرای دوره‌ای
./cleaner.sh stop
```

## اجرا از روی لوکال (ولی روی سرور)

```bash
# وضعیت cleaner روی سرور
./remote-cleaner.sh status

# شروع حالت دوره‌ای روی سرور
./remote-cleaner.sh start --interval 900 --max-disk-percent 88

# اجرای یک سیکل کلین روی سرور
./remote-cleaner.sh once

# توقف cleaner دوره‌ای روی سرور
./remote-cleaner.sh stop
```

نمونه با تنظیم SSH:

```bash
./remote-cleaner.sh -s onlineshop-prod -u ubuntu -k ~/.ssh/ar-online-shop-privatekey.pem status
```

## پارامترهای پرکاربرد

```bash
--interval <sec>
--image-retain-hours <hours>
--build-cache-retain-hours <hours>
--container-retain-hours <hours>
--network-retain-hours <hours>
--max-disk-percent <n>
--max-mem-percent <n>
--max-swap-percent <n>
--workspace-dir <path>
--tmp-retain-hours <hours>
--builder-prune-all
--prune-volumes
--aggressive
--host-cleanup
--clean-workspace-tmp
--truncate-nginx-logs
--apt-clean
--dry-run
```

## رفتار پیش‌فرض امن

- نگه‌داشتن داده‌های جدیدتر:
  - image ها: `168h`
  - build cache: `72h`
  - stopped container ها: `24h`
  - network های بلااستفاده: `168h`
- به‌صورت پیش‌فرض volume prune انجام نمی‌شود مگر با `--prune-volumes`.
- به‌صورت پیش‌فرض aggressive image prune انجام نمی‌شود مگر با `--aggressive`.
- به‌صورت پیش‌فرض همه cacheهای unused مربوط به BuildKit پاک نمی‌شوند مگر با `--builder-prune-all`.
- به‌صورت پیش‌فرض فایل‌های host پاکسازی نمی‌شوند مگر یکی از فلگ‌های host cleanup صریحاً فعال شود.
- فلگ `--host-cleanup` شامل `--clean-workspace-tmp`، `--truncate-nginx-logs` و `--apt-clean` است.
- مقدار پیش‌فرض `--workspace-dir` همان workspace ریپویی است که `scripts/cleaner` داخل آن قرار دارد؛ هنگام اجرای متفاوت، با `CLEANER_WORKSPACE_DIR` یا خود فلگ override کنید.

## محدوده پاکسازی Host

پاکسازی host عمداً محدود است:

- `--clean-workspace-tmp` فقط artifactهای قدیمی build و فایل‌های patch/tmp سطح اول `workspace/tmp` را حذف می‌کند.
- `--truncate-nginx-logs` فایل‌های `workspace/infrastructure/nginx/logs/access.log` و `error.log` را truncate می‌کند.
- `--apt-clean` وقتی process با root اجرا شده باشد یا passwordless sudo در دسترس باشد، `apt-get clean` را اجرا می‌کند؛ در غیر این صورت warning می‌دهد و آن مرحله را skip می‌کند.

این ابزار data directory سرویس‌ها، volumeهای Docker، فایل‌های دیتابیس، دیتای blob مربوط به Nexus، دیتای GitLab یا دیتای MinIO را حذف نمی‌کند.

## فایل‌های Runtime

- PID: `scripts/cleaner/logs/cleaner.pid`
- Log: `scripts/cleaner/logs/cleaner.log`

## نمونه راه‌اندازی روی سرور

```bash
cd /path/to/OnlineShop/scripts/cleaner
./cleaner.sh start --interval 900 --max-disk-percent 88 --max-mem-percent 90
./cleaner.sh status
```

## نمونه آزادسازی فضای یک‌باره

```bash
./cleaner.sh once \
  --builder-prune-all \
  --build-cache-retain-hours 0 \
  --image-retain-hours 0 \
  --container-retain-hours 0 \
  --network-retain-hours 0 \
  --aggressive \
  --host-cleanup
```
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
- 2026-04-28: افزودن فلگ‌های opt-in برای پاکسازی کامل BuildKit cache و پاکسازی امن فایل‌های host؛ cleanup workspace اکنون به‌صورت پیش‌فرض از ریپوی دربرگیرنده استفاده می‌کند و apt cache cleanup بدون sudo به‌شکل امن skip می‌شود.
- 2026-02-17: تکمیل ساختاری سکشن‌های استاندارد طبق حاکمیت مستندسازی.

## Ownership
- Owner: Platform Engineering
