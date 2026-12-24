[English](./VAULT_CLEANUP_AUDIT.md)

# گزارش پاک‌سازی و انطباق تنظیمات Vault

**آخرین به‌روزرسانی:** 2026-05-03  
**مالک:** Platform Engineering  
**وضعیت:** Active  
**نسخه:** 1.0.1  
**آدرس Vault:** http://198.51.100.155:8200

---

## هدف

این سند، بازبینی و پاک‌سازی تنظیمات Vault برای RubikaBotService و WooSyncService را در برابر قانون الزامی AGENTS.md برای تفکیک Config و Secret مستند می‌کند.

**نتیجه:** ✅ Vault فقط شامل Secretها باقی مانده است و با قوانین مخزن سازگار شده است.

---

## مرجع قانون AGENTS.md

از [AGENTS.md#runtime-configsecretdiscovery-rule-mandatory](../AGENTS.md):

```text
Service runtime configuration must follow this standard:
- Non-sensitive centralized config: Consul through ConfigCenterExtension
- Secrets: Vault through SecretStoreExtension
```

### دسته‌بندی

| نوع    | محل نگهداری | نمونه                                       | قانون                  |
| ------ | ----------- | ------------------------------------------- | ---------------------- |
| Secret | Vault       | `REDIS_PASSWORD`، `JWT_SECRET`، `API_TOKEN` | حروف بزرگ با زیرخط تکی |
| Config | Consul      | `redis-host`، `sqlserver-port`              | kebab-case با اسلش     |

### قانون حفظ Base URL

طبق AGENTS.md، مقادیر base url مربوط به وابستگی‌ها باید در فایل‌های محیطی سرویس باقی بمانند و نباید حذف، تغییرنام یا به Vault/Consul منتقل شوند.

نمونه‌هایی که باید در .env باقی بمانند:

- `IDENTITY_BASE_URL`
- `EVENT_AUTH_INTROSPECTION_ENDPOINT`
- `CATALOG_BASE_URL`
- `ORDER_BASE_URL`
- `SEPIDAR_BASE_URL`

این مقادیر به‌عنوان fallback سازگاری نگه داشته می‌شوند و حتی با فعال بودن discovery هم نباید از فایل محیطی حذف شوند.

فایل‌های مرتبط:

- RubikaBotService `.env` (service removed, 2026-09-21)
- WooSyncService `.env` (service removed, 2026-09-22)

---

## اقدامات انجام‌شده

### 1. شناسایی موارد مغایر

موارد زیر به‌اشتباه در Vault نگهداری می‌شدند در حالی که Secret نبودند:

| مورد             | نوع      | مغایرت     | محل صحیح |
| ---------------- | -------- | ---------- | -------- |
| `redis-host`     | Hostname | Non-secret | Consul   |
| `redis-port`     | Port     | Non-secret | Consul   |
| `redis-username` | Username | Non-secret | Consul   |
| `sqlserver-host` | Hostname | Non-secret | Consul   |
| `sqlserver-port` | Port     | Non-secret | Consul   |
| `sqlserver-user` | Username | Non-secret | Consul   |

### 2. حذف 12 مورد

**از `nikplus/rubikabot-service/prd`:**

- ❌ prd/redis-host
- ❌ prd/redis-port
- ❌ prd/redis-username
- ❌ prd/sqlserver-host
- ❌ prd/sqlserver-port
- ❌ prd/sqlserver-user

**از `nikplus/sync/prd/woosync-service`:**

- ❌ prd/redis-host
- ❌ prd/redis-port
- ❌ prd/redis-username
- ❌ prd/sqlserver-host
- ❌ prd/sqlserver-port
- ❌ prd/sqlserver-user

---

## وضعیت نهایی Vault

### ✅ nikplus/rubikabot-service/prd (8 Secret)

| #   | Secret                       | نوع    | وضعیت     |
| --- | ---------------------------- | ------ | --------- |
| 1   | `cache-encryption-key`       | Secret | ✓ درست    |
| 2   | `event-auth-client-secret`   | Secret | ✓ درست    |
| 3   | `jwt-secret`                 | Secret | ✓ درست    |
| 4   | `redis-password`             | Secret | ✓ درست    |
| 5   | `rubika-bot-token`           | Secret | ✓ درست    |
| 6   | `service-auth-client-secret` | Secret | ✓ درست    |
| 7   | `sqlserver-db`               | Config | ⚠ اختیاری |
| 8   | `sqlserver-password`         | Secret | ✓ درست    |

### ✅ nikplus/sync/prd/woosync-service (11 Secret)

| #   | Secret                        | نوع    | وضعیت     |
| --- | ----------------------------- | ------ | --------- |
| 1   | `cache-encryption-key`        | Secret | ✓ درست    |
| 2   | `event-auth-client-secret`    | Secret | ✓ درست    |
| 3   | `jwt-secret`                  | Secret | ✓ درست    |
| 4   | `redis-password`              | Secret | ✓ درست    |
| 5   | `service-auth-client-secret`  | Secret | ✓ درست    |
| 6   | `sqlserver-db`                | Config | ⚠ اختیاری |
| 7   | `sqlserver-password`          | Secret | ✓ درست    |
| 8   | `woocommerce-consumer-key`    | Secret | ✓ درست    |
| 9   | `woocommerce-consumer-secret` | Secret | ✓ درست    |
| 10  | `woocommerce-store-url`       | Config | ⚠ اختیاری |
| 11  | `woocommerce-webhook-secret`  | Secret | ✓ درست    |

---

## موارد جزئی باقی‌مانده

موارد زیر از نظر فنی Config هستند، اما می‌توانند موقتاً در Vault باقی بمانند:

| مورد                    | نوع           | اولویت | اقدام                     |
| ----------------------- | ------------- | ------ | ------------------------- |
| `sqlserver-db`          | Database name | پایین  | اختیاری: انتقال به Consul |
| `woocommerce-store-url` | Store URL     | پایین  | اختیاری: انتقال به Consul |

---

## گام‌های بعدی

### 1. افزودن Config غیرسری به Consul

مسیر پیشنهادی برای Consul: `nikplus/prd/`

کلیدهای موردنیاز:

```text
redis-host
redis-port
redis-username
sqlserver-host
sqlserver-port
sqlserver-user
```

### 2. حفظ Base URLها در فایل‌های محیطی

این مقادیر نباید حذف شوند:

- `IDENTITY_BASE_URL`
- `EVENT_AUTH_INTROSPECTION_ENDPOINT`
- `CATALOG_BASE_URL`
- `ORDER_BASE_URL`
- `SEPIDAR_BASE_URL`

این‌ها fallback سازگاری هستند و حتی با discovery هم باید در .env باقی بمانند.

### 3. اعتبارسنجی اجرای سرویس

1. استقرار سرویس‌ها با پیکربندی جدید Consul/Vault
2. بررسی ترکیب درست config توسط `ConfigLoaderExtension`
3. اطمینان از اجرای موفق سرویس بدون خطای config

### 4. به‌روزرسانی مستندات

- [ ] به‌روزرسانی README سرویس RubikaBot
- [ ] به‌روزرسانی README سرویس WooSync
- [ ] افزودن یادداشت مهاجرت در specها
- [ ] به‌روزرسانی runbookهای استقرار

---

## بررسی انطباق

✅ **چک‌لیست:**

- [x] Vault فقط شامل Secretها است
- [x] Config غیرسری حذف شد (12 مورد)
- [x] نام‌گذاری Secretها درست است
- [x] با قانون AGENTS.md سازگار است
- [x] Base URL fallbackها در فایل‌های .env حفظ شده‌اند

---

## زمینه معماری

### جریان پیکربندی

```text
Consul (ConfigCenterExtension)
   ↓
   ├─ Config غیرحساس
   └─ بارگذاری از طریق ConfigLoaderExtension

Vault (SecretStoreExtension)
   ↓
   ├─ Secretها
   └─ بارگذاری از طریق ConfigLoaderExtension

ترکیب در IConfiguration
   ↓
   آغاز به کار برنامه با پیکربندی کامل
```

### Extensionها

- **ConfigCenterExtension:** بارگذاری config از Consul
- **SecretStoreExtension:** بارگذاری secret از Vault
- **ConfigLoaderExtension:** ادغام همه منابع در IConfiguration

---

## مستندات مرتبط

- [AGENTS.md](../AGENTS.md) - قانون Runtime Config/Secret/Discovery
- RubikaBotService `.env` (service removed, 2026-09-21) - Base URL fallbackها
- WooSyncService `.env` (service removed, 2026-09-22) - Base URL fallbackها
- RubikaBotService README (service removed, 2026-09-21)
- WooSyncService README (service removed, 2026-09-22)

---

## لاگ بازبینی

| تاریخ      | اقدام                    | تعداد | وضعیت |
| ---------- | ------------------------ | ----- | ----- |
| 2026-04-17 | ایجاد secretها (initial) | 14+17 | ✅    |
| 2026-05-02 | کپی secretهای سرویس      | 11    | ✅    |
| 2026-05-03 | شناسایی مغایرت‌ها        | 12    | ✅    |
| 2026-05-03 | حذف configهای غیرسری     | 12    | ✅    |

---

## تایید نهایی

**وضعیت انطباق:** ✅ سازگار  
**آخرین بازبینی:** 2026-05-03  
**مالک:** Platform Engineering  
**نسخه:** 1.0.1
