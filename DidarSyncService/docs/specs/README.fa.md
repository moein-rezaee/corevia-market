[English](./README.md) | [فارسی](./README.fa.md)

# DidarSyncService OpenSpect

> ⚠️ **منسوخ‌شده (DEPRECATED)** — DidarSyncService با provider دیدار توی ریپوی `corevia-sync` جایگزین شده. هیچ فیچر جدیدی اینجا اضافه نکنید. این سرویس در یک پاک‌سازی بعدی، بعد از اینکه corevia-sync کاملاً جایگزینش شد، از corevia-market حذف خواهد شد. برای پیاده‌سازی فعال به corevia-sync مراجعه کنید.

این پوشه منبع طراحی مرحله‌ای `DidarSyncService` است. هدف این است که هر کانتکست پیاده‌سازی بتواند یک مرحله را کامل کند، تست همان مرحله را اضافه یا بروزرسانی کند، و همین مستندات را همزمان اصلاح کند.

## ترتیب خواندن

1. `overview.fa.md`: هدف سرویس، مرزها، جریان‌های اصلی.
2. `contracts.fa.md`: قراردادهای دامنه، آداپتر، runtime، persistence و API.
3. `acceptance.fa.md`: سناریوهای پذیرش که معیار Done هستند.
4. `phases/00-roadmap.fa.md`: فازهای پیاده‌سازی با خروجی و spec update اجباری.
5. `phases/13-sync-correctness-and-runtime-migration.fa.md`: OpenSpec اصلاحی برای صحت sync، هم‌راستایی با WooSync، مهاجرت runtime و failure handling مشترک مشتری.
6. `changelog.fa.md`: تغییرات طراحی و پیاده‌سازی.

## قواعد OpenSpect

- هر تغییر رفتاری باید در همان PR/تغییر، `overview` یا `contracts` یا `acceptance` را بروزرسانی کند.
- هر فاز فقط وقتی Done است که checklist همان فاز کامل و changelog بروزرسانی شده باشد.
- اگر contract دیدار یا سپیدار در زمان پیاده‌سازی دقیق‌تر شد، فرضیات این مستند باید به contract قطعی تبدیل شوند.
- منطق attribute-based از WooSync نباید به این سرویس منتقل شود.
