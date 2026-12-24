[English](./changelog.md) | [فارسی](./changelog.fa.md)

# تغییرات Spec سرویس OTP

## ۰.۴.۵ (2026-09-03)
- زمان پاسخ API مربوط به OTP از تماس کند provider پیامک جدا شد و صف محدود داخل فرایند با چهار worker تحویل اضافه شد.
- مدیریت صریح فشار صف اضافه شد؛ در صورت شکست پذیرش notification، state قدیمی OTP حذف می‌شود.
- مشاهده‌پذیری timeout مربوط به provider اضافه و نسخه runtime سرویس OTP به `2.0.13` افزایش یافت.

## 0.4.4 (2026-07-11)
- شماره موبایل تأییدشده برای ارسال Push مکمل همراه OTP منتقل می‌شود.
- نسخه OTPService به `2.0.10` افزایش یافت.

## 0.4.3 (2026-04-13)
- کلیدهای مرده `OTP_DISCOVERY_*` از env محلی حذف شدند و metadata مربوط به discovery فقط در state عملیاتی Consul نگه داشته می‌شود.
- reference صریح پروژه API به `ServiceDiscoveryExtension` اضافه شد.
- شواهد migration runtime با readهای واقعی Consul، Vault و Swagger از سرور به‌روزرسانی شد، نام‌گذاری discovery OTP به `nikplus-prd-online-shop-otp-service-5254` نرمال شد، و keyهای `ServiceDiscovery:Services:Notification` در Consul اضافه شدند.

## 0.4.2 (2026-04-09)
- انتقال متمرکز runtime برای `Swagger:*` در Consul کامل شد (با حفظ appsettings به‌عنوان default محلی).
- طبقه‌بندی کلیدها در overview/contracts برای Swagger و endpoint مربوط به verify به‌روزرسانی شد.

## 0.4.1 (2026-04-09)
- provisioning کامل runtime متمرکز OTP انجام شد (config در Consul، secret در Vault، registration در Consul discovery).
- شواهد validate بر پایه checklist و وضعیت سلامت discovery به spec اضافه شد.
- قرارداد ترتیبی صریح اضافه شد: cleanup -> provisioning/verification متمرکز -> تغییرات CI/CD.

## 0.4.0 (2026-04-09)
- ساختار specها بر اساس templateهای runtime migration بازنویسی شد (`overview`، `contracts`، `acceptance`).
- قراردادهای صریح Consul/Vault/ConfigLoader و ترتیب bootstrap اضافه شد.
- گیت‌های validate مربوط به discovery و checklist اجرایی اضافه شد.
- قواعد cleanup محلی و bootstrap variable governance به‌روزرسانی شد.

## 0.3.0 (2026-02-17)
- محتوای baseline عمومی با نسخه service-aware جایگزین شد.
- قراردادهای مسئولیت/وابستگی/سناریوهای منفی صریح اضافه شد.

## 0.2.0 (2026-02-17)
- baseline اولیه specهای سرویس (`overview`، `contracts`، `acceptance`) تکمیل شد.

## 0.1.0
- ایجاد baseline اولیه spec سرویس.

## Purpose

هدف اصلی و کاربرد این بخش یا ماژول.
## Scope

محدوده و بازه تاثیر این بخش.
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
