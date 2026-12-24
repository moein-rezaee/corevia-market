# نگهداشت پکیج‌های Proxy در Nexus

[English](./README.md) | [فارسی](./README.fa.md)

## هدف

اسکریپت APIمحور برای retention کش‌های proxy Nexus روی `srv-nikplus-155`. حذف کامپوننت‌های کش‌شده‌ی قدیمی (فقط proxy NuGet/npm) از طریق REST API انجام می‌شود، نه با دستکاری مستقیم فایل‌های خام blob.

## دامنه

- فقط repository‌های proxy: `nuget.org-proxy` و `npm-proxy`.
- repository‌های hosted مانند `nuget-hosted` صراحتاً توسط اسکریپت رد می‌شوند و هرگز دست‌کاری نمی‌شوند.
- حالت پیش‌فرض dry-run است؛ حذف واقعی فقط با `--apply` انجام می‌شود.

## پیش‌نیازها

- `bash`
- `curl`
- `jq`
- دسترسی شبکه به Nexus REST API (`$NEXUS_BASE_URL`)
- اعتبار Nexus با مجوز delete روی repository‌های هدف

## تنظیمات

| متغیر                 | توضیح                                          | پیش‌فرض                        |
| ---------------------- | ------------------------------------------------ | -------------------------------- |
| `NEXUS_BASE_URL`       | آدرس پایه‌ی Nexus API                           | `http://198.51.100.155:8081`       |
| `NEXUS_REPOSITORIES`   | لیست repository‌های proxy با کاما                | `nuget.org-proxy,npm-proxy`      |
| `NEXUS_USER`           | نام کاربری Nexus (برای دسترسی حذف لازم است)      | تنظیم‌نشده                     |
| `NEXUS_PASS`           | رمز عبور Nexus (برای دسترسی حذف لازم است)        | تنظیم‌نشده                     |

اعتبارنامه‌ها باید هنگام اجرا از طریق متغیر محیطی داده شوند؛ هیچ اعتبار پیش‌فرضی داخل اسکریپت نیست.

## اجرا

```bash
cd scripts/nexus-package-retention
export NEXUS_USER=admin
export NEXUS_PASS='***'

# فقط گزارش (پیش‌فرض): کامپوننت‌های قدیمی‌تر از ۱۸۰ روز
./nexus-package-retention.sh --older-than 180 --report /tmp/nexus-package-retention.tsv

# اعمال حذف به‌صورت غیرتعاملی
./nexus-package-retention.sh --apply --yes --older-than 180
```

گزینه‌ها: `--nexus-url URL`، `--repos CSV`، `--older-than DAYS` (پیش‌فرض `180`)، `--apply`، `--yes`/`-y`، `--report FILE`، `--help`/`-h`.

حذف از طریق Nexus REST API انجام می‌شود (`DELETE /service/rest/v1/components/{id}`) و هرگز فایل‌های خام زیر `nexus/data/blobs` را حذف نمی‌کند. بعد از بررسی، task پاکسازی/compact Blobstore خود Nexus باید جداگانه اجرا شود تا فضای دیسک آزاد شود.

## راستی‌آزمایی

- ابتدا با `--older-than <N>` و بدون `--apply` اجرا کنید و خروجی چاپ‌شده/`--report` را بررسی کنید.
- مطمئن شوید هر repository پردازش‌شده یکی از `nuget.org-proxy` یا `npm-proxy` است؛ اسکریپت برای هر نام دیگری با خطا خارج می‌شود.

## عیب‌یابی

- `curl and jq are required`: هر دو ابزار را قبل از اجرا نصب کنید.
- `Refusing non-proxy repository: <name>`: اسکریپت فقط `nuget.org-proxy` و `npm-proxy` را می‌پذیرد؛ نام‌های دیگر را از `--repos`/`NEXUS_REPOSITORIES` حذف کنید.
- خطای `401`/`403` روی حذف: بررسی کنید `NEXUS_USER`/`NEXUS_PASS` مجوز حذف روی repository هدف را دارند.

## تاریخچه تغییرات

- ۱۴۰۵/۰۵/۰۸ (۲۰۲۶-۰۷-۳۰): نسخه اولیه اسکریپت و مستندات.
- ۱۴۰۵/۰۶/۲۶ (۲۰۲۶-۰۹-۱۷): روی `develop` بازپایه‌گذاری شد و مستندات با استاندارد کورویا (لینک متقابل دوزبانه، بخش‌های الزامی) هم‌راستا شد.

## مالکیت

Product Engineering
