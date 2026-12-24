[English](./overview.md)

# مشخصات Overview برای SecretStoreExtension

## هدف
تعریف یک قرارداد reusable برای مدیریت سکرت با معماری پورت-اداڤتر.

## محدوده
- قرارداد provider-agnostic برای خواندن/نوشتن سکرت.
- انتخاب پروایدر پیش‌فرض از طریق factory.
- پروایدر اولیه: Vault KV v2.

## معماری
- Ports: `Abstractions/`
- Core: `Core/`
- Adapter: `Vault/`

## خارج از محدوده
- گردش‌کار چرخش سکرت.
- مدیریت lifecycle policyهای Vault.

## آخرین به‌روزرسانی
- 2026-04-07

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