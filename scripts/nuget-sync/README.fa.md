# همگام‌سازی NuGet با Nexus

[English](./README.md)

این اسکریپت پکیج‌های NuGet مورد استفاده پروژه را با Nexus همگام می‌کند و ساختار امن `hosted + proxy + group` را به‌صورت غیرمخرب برقرار می‌سازد.

## کارهایی که اسکریپت انجام می‌دهد

- اطمینان از وجود ریپازیتوری‌های NuGet در Nexus:
  - `nuget-hosted`
  - `nuget.org-proxy`
  - `nuget-group`
- حفظ کامل پکیج‌های موجود در `hosted` بدون حذف یا بازسازی ریپو.
- اصلاح اعضای `group` در صورت ناقص بودن (افزودن hosted و proxy).
- اجرای restore، اسکن پکیج‌های پروژه و آپلود پکیج‌های کمبود به hosted.
- بررسی وجود پکیج با Search API نکسوس (به‌جای مسیر خام فایل).

## پشتیبانی در نسخه رایگان نکسوس

این سناریو در Nexus Repository OSS (نسخه رایگان) پشتیبانی می‌شود و ریپوهای NuGet از نوع `hosted`، `proxy` و `group` قابل استفاده هستند.

## پیش‌نیازها

- Bash
- `dotnet`
- `curl`
- `jq`
- دسترسی مدیریتی یا دسترسی مدیریت ریپو در Nexus

## شروع سریع

```bash
cd scripts/nuget-sync
chmod +x nuget-sync.sh

# فقط ایجاد/بررسی ریپوها (برای اجرای اول پیشنهاد می‌شود)
./nuget-sync.sh --ensure-only -y

# همگام‌سازی کامل
./nuget-sync.sh -y

# حالت آزمایشی بدون اعمال تغییر
./nuget-sync.sh --dry-run
```

## گزینه‌های مهم

- `--ensure-only` فقط بررسی/ایجاد ریپوها و خروج
- `--ensure-repos` اجرای مرحله ensure قبل از sync (پیش‌فرض)
- `--no-ensure-repos` غیرفعال‌سازی ensure
- `--nexus-url` آدرس پایه نکسوس
- `--hosted-repo`، `--proxy-repo`، `--group-repo` نام ریپوها
- `--proxy-remote-url` آدرس upstream ریپازیتوری proxy
- `--url` بازنویسی آدرس آپلود hosted
- `--group-url` بازنویسی آدرس group
- `--check-repo` ریپازیتوری مبنا برای چک وجود پکیج (پیش‌فرض: group)
- `--skip-restore` رد کردن restore
- `--dry-run` اجرای بدون تغییر واقعی

## متغیرهای محیطی

- `NEXUS_URL`
- `NEXUS_HOSTED_REPO`
- `NEXUS_PROXY_REPO`
- `NEXUS_GROUP_REPO`
- `NEXUS_PROXY_REMOTE_URL`
- `NEXUS_REPO_URL`
- `NEXUS_GROUP_URL`
- `NEXUS_CHECK_REPO`
- `NEXUS_USER`
- `NEXUS_PASS`
- `PROJECT_ROOT`
- `NUGET_CACHE`

`NEXUS_USER` و `NEXUS_PASS` ورودی‌های runtime و الزامی هستند؛ اسکریپت fallback credential ذخیره‌شده در repository ندارد.

## تضمین غیرمخرب بودن

- `nuget-hosted` هیچ‌وقت حذف یا بازسازی نمی‌شود.
- اگر `proxy` یا `group` وجود نداشته باشد ساخته می‌شود.
- اگر `group` وجود داشته باشد اما اعضا ناقص باشند، فقط اعضا اصلاح می‌شوند.

## نمونه اجرا

```bash
./nuget-sync.sh \
  --nexus-url http://nexus.example.invalid:8081 \
  --hosted-repo nuget-hosted \
  --proxy-repo nuget.org-proxy \
  --group-repo nuget-group \
  --ensure-repos -y
```

## Purpose

این سند راهنمای عملیاتی و یکپارچه‌سازی `nuget-sync` را ارائه می‌کند.

## Scope

- نمای کلی رفتار سرویس
- راهنمای پیکربندی و استفاده
- مرجع اعتبارسنجی و رفع اشکال

## Prerequisites

- وابستگی‌های اجرایی موردنیاز نصب شده باشند
- متغیرهای محیطی موردنیاز تنظیم شده باشند
- دسترسی لازم به سرویس‌های وابسته موجود باشد

## Configuration

- از بخش‌های پیکربندی موجود در همین فایل به‌عنوان مرجع اصلی استفاده کنید
- secretها را فقط در environment variable نگه دارید

## Run / Usage

- از دستورات اجرا و مثال‌های همین فایل استفاده کنید

## Validation / Verification

- جریان‌های مستندشده را با پیاده‌سازی فعلی و `scripts/docs/audit.sh` اعتبارسنجی کنید

## Troubleshooting

- ابتدا لاگ سرویس، مقادیر کانفیگ و دسترسی به وابستگی‌ها را بررسی کنید

## Change Log

- 2026-03-29: سکشن‌های استاندارد برای هم‌راستایی با حاکمیت مستندسازی اضافه شد.

## Ownership

- تیم nuget-sync
