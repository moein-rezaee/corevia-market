# نمای کلی مهاجرت Runtime برای CustomerService

[English](./overview.md) | [فارسی](./overview.fa.md)

## Context
- سرویس: `CustomerService`
- مالک migration: تیم CustomerService + Platform Engineering
- shared extensionهای مرتبط:
	- `ConfigCenterExtension`
	- `SecretStoreExtension`
	- `ConfigLoaderExtension`
	- `Logging`
	- `ErrorHandling`
- محیط‌های deployment/runtime مرتبط:
	- docker-compose محلی
	- job استقرار `customer-service` در GitLab
	- runtime پروداکشن در `~/workspace/services/prod/customer-service`

## Current State
- فایل‌های runtime محلی فعلی:
	- `CustomerService.Api/appsettings.json`: پیش‌فرض‌های غیرحساس برای Swagger/HttpClientRest/DataSync/Sepidar/provider mode.
	- `CustomerService.Api/.env`: کلیدهای bootstrap/provider به‌همراه URLهای fallback سازگاری و نسخه سرویس.
	- `docker-compose.yml`: mount فایل‌های appsettings/.env و اجرای `customerservice`.
	- `CustomerService.Api/Program.cs`: `AddConfigLoaderExtension(...)` قبل از options binding و قبل از registrationهای وابسته به config اجرا می‌شود.
- وضعیت متمرکز فعلی:
	- کانفیگ Consul: کلیدهای سرویس زیر `nikplus/online-shop/prd/customer-service`.
	- سکرت‌های Vault: مسیر سرویس زیر `nikplus/online-shop/prd/customer-service`.
	- Consul service discovery: نام سرویس `customer-service` و مسیر سلامت `/health`.
- ریسک/مسائل runtime فعلی:
	- شواهد خوانایی providerهای runtime و شواهد canonical discovery باید با credential واقعی runtime تکمیل شوند.

## Target State
- کانفیگ غیرحساس که باید به Consul منتقل شود:
	- `Jwt/*`، `Swagger/*`، `ServiceDiscovery/Services/*`، `Sepidar/*` (پیش‌فرض‌های غیر-discovery پروایدر)، `HttpClientRest/*`، `DataSync/*`، بخشی از `ServiceProvider/*` و policyهای auth.
- سکرت‌هایی که باید به Vault منتقل شوند:
	- `JWT_SECRET`، `SERVICE_AUTH_CLIENT_SECRET`، credentialهای database/cache و token/credential providerها.
- metadataهای service discovery/health به‌صورت عملیاتی در Consul agent/catalog مدیریت می‌شوند و جزو app-config زیر prefix سرویس نیستند.
- فایل‌های local که بعد از migration باقی می‌مانند:
	- `appsettings.json` با پیش‌فرض‌های غیرحساس محلی.
	- `.env` با کلیدهای bootstrap/provider و نسخه سرویس.
- فایل‌ها/کلیدهای local که بعد از migration حذف می‌شوند:
	- secretها و credentialها و endpointهای runtime از `.env` محلی.

## Scope
- In scope:
	- migration ترتیب bootstrap در Program.cs با `ConfigLoaderExtension`.
	- ثبت DI برای abstractionهای ConfigCenter/SecretStore.
	- پاکسازی `.env` به حالت bootstrap-only.
	- همسوسازی deploy GitLab با متغیرهای مشترک runtime و مشتق suffix سرویس.
	- به‌روزرسانی specها برای runtime migration.
- Out of scope:
	- provisioning واقعی کلیدهای Consul/Vault در محیط production.
	- عملیات runtime خارج از repository برای ثبت سرویس در Consul.

## Key Classification Summary
- کلیدهای Consul برای create/update:
	- `service-provider/default-provider`
	- `sepidar/timeout-seconds`
	- `sepidar/cache-ttl/*`
	- `sepidar/division-types/*`
	- `http-client-rest/*`
	- `data-sync/jobs/*`
	- (بدون کلید discovery در app-config زیر prefix سرویس)
- کلیدهای Vault برای create/update:
	- `JWT_SECRET`
	- `SERVICE_AUTH_CLIENT_SECRET`
	- `SQLSERVER_HOST`, `SQLSERVER_PORT`, `SQLSERVER_DB`, `SQLSERVER_USER`, `SQLSERVER_PASSWORD`
	- `REDIS_HOST`, `REDIS_PORT`, `REDIS_USERNAME`, `REDIS_PASSWORD`
	- `CACHE_ENCRYPTION_KEY`
- registration/checkهای discovery برای create/update:
	- Service: `customer-service`
	- Health endpoint: `/health`
- کلیدهای برنامه‌ریزی‌شده برای حذف از local:
	- تمام secret/credential/runtime endpointهای فوق از `.env` محلی.

## Risks
- mismatch در policy یا provider access: دسترسی ناکافی ACL در Consul/Vault ممکن است fallback را فعال کند.
- مشکل bootstrap order: مصرف‌کننده‌های config قبل از `AddConfigLoaderExtension(...)` مقدار بخوانند.
- ریسک silent fallback: fallback طبق spec مشترک مجاز است، اما باید قابل مشاهده در لاگ بماند.
- ریسک سازگاری deployment/runtime: اگر کلیدهای متمرکز قبل از deploy provision نشوند، سرویس روی fallback محلی می‌ماند.

## Purpose

هدف اصلی و کاربرد این بخش یا ماژول.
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
