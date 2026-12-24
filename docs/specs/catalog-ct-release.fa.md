[English](./catalog-ct-release.md)

# انتشار CT کاتالوگ

## Purpose

هدف این سند، ثبت منبع امن نسخهٔ انتشار کاتالوگ مبتنی بر CT است.

## Scope

این سند برای jobهای build و deploy image کاتالوگ کاربرد دارد.

## Prerequisites

نسخهٔ پروژهٔ Catalog API باید برای انتشار جدید افزایش یافته باشد.

## Configuration

نسخهٔ image از `CatalogService.Api.csproj` خوانده می‌شود و هنگام deploy همان
نسخهٔ اعتبارسنجی‌شده روی `.env` محیط runtime مقصد نوشته می‌شود.

## Run / Usage

تغییر را روی `develop` push کنید تا pipeline مارکت build و deploy کاتالوگ را
انجام دهد.

## Validation / Verification

jobهای change-policy، مستندات، build و deploy باید با موفقیت تمام شوند.

## Troubleshooting

اگر release policy خطا داد، افزایش نسخهٔ csproj نسبت به release قبلی و عدم commit
شدن `.env` حساس را بررسی کنید.

## Change Log

- ۱۴۰۵-۰۶-۲۶: نسخه‌بندی انتشار CT کاتالوگ با فایل پروژه هم‌راستا شد.

## Ownership

مالک این تنظیمات، تیم نگه‌داری سرویس‌های Market است.
