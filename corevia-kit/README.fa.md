[English](./README.md)

# سورس پین‌شدهٔ Corevia Kit

## Purpose

این پوشه سورس پین‌شدهٔ `Corevia.Kit.DatabaseConnection` را نگه می‌دارد تا تا زمان انتشار پکیج NuGet، ساخت Identity در Market به checkout بیرونی وابسته نباشد.

## Scope

پروژه‌های پکیج از revision ثبت‌شده در `UPSTREAM.yml` کپی شده‌اند. این README محلی است، چون README مخزن Kit به اسنادی بیرون از این نسخهٔ کپی‌شده پیوند دارد.

## Prerequisites

برای restore و build پروژه‌های Identity به .NET 9 SDK و تنظیم NuGet مارکت نیاز است.

## Configuration

کد کپی‌شدهٔ پکیج را در Market تغییر ندهید. هنگام همگام‌سازی از Corevia Kit مقدار `UPSTREAM.yml` را به‌روز کنید.

## Run / Usage

پروژهٔ `IdentityService.Infrastructure.Database.csproj` به این پروژه‌ها ارجاع می‌دهد و CI مارکت آن‌ها را همراه بقیهٔ Identity restore و build می‌کند.

## Validation / Verification

پس از تغییر revision سورس، تست‌های Identity MCP را اجرا کنید و `IdentityService.Api` را build کنید.

## Troubleshooting

اگر ارجاع پروژه‌ای پیدا نشد، فایل‌های کپی‌شده را با revision و مسیر ثبت‌شده در `UPSTREAM.yml` مقایسه کنید.

## Change Log

تغییرات اصلی پکیج در `packages/DatabaseConnection/docs/specs/changelog.md` و نسخهٔ فارسی آن ثبت می‌شود.

## Ownership

مالک سورس پکیج Corevia Kit است؛ Market این نسخهٔ پین‌شده را برای build قابل‌بازتولید نگه می‌دارد تا زمان انتشار پکیج در Nexus.
