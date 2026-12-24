[English](./CONTRIBUTING.md)

# مشارکت در OnlineShop

آخرین به‌روزرسانی: 2026-04-12
مالک: Platform Engineering
وضعیت: فعال
نسخه: 1.0.0

## هدف
این راهنما فرایند مشارکت را توضیح می‌دهد، شامل الزامات افزایش version و به‌روزرسانی documentation.

## پیش‌نیازها
- Git محلی تنظیم شده
- Git hooks نصب شده: `bash scripts/setup-git-hooks.sh`
- آشنایی با ساختار پروژه

## جریان کار مشارکت

### مرحله 1: ایجاد شاخه Feature
```bash
git checkout -b feature/your-feature
```

### مرحله 2: تغییرات کد
فایل‌های کد را ویرایش کنید (.cs, .ts, .vue, وغیره)

### مرحله 3: به‌روزرسانی Version (الزامی)
اگر کد را تغییر دادید، MUST version را bump کنید:

**برای سرویس‌های بک‌اند** (.csproj):
```xml
<PropertyGroup>
  <Version>1.2.3</Version>  ← این را Bump کنید
</PropertyGroup>
```

**برای فرانت‌اند** (package.json):
```json
{
  "version": "1.2.3"  ← این را Bump کنید
}
```

**برای محیط** (.env):
```
SERVICENAME_APP_VERSION=1.2.3  ← این را Bump کنید
```

استفاده کنید [Semantic Versioning](https://semver.org):
- **MAJOR.MINOR.PATCH**
- Breaking change → MAJOR++
- Feature جدید → MINOR++
- Bug fix → PATCH++

### مرحله 4: به‌روزرسانی Documentation (الزامی)
برای هر تغییر کد، MUST documentation مرتبط را به‌روز کنید:

**کدام Docs را به‌روز کنید:**
| تغییر | به‌روزرسانی |
|---------|--------|
| `.cs` فایل | Service README + `/docs/specs/` |
| `.ts`, `.vue` فایل | `/../corevia-nikplus-ui/docs/` |
| `docker-compose.yml` | `/infrastructure/docs/` |
| `.gitlab-ci.yml` | `/docs/guidelines/` + AGENTS.md |
| `*.sql` migration | Service README + specs |

**معیار Documentation:**
- ببینید: [docs/standards/DOCUMENTATION_STANDARD.md](./docs/standards/DOCUMENTATION_STANDARD.md)
- بخش‌های الزامی: Purpose, Scope, Prerequisites, Configuration, Run/Usage, Validation, Troubleshooting, Changelog, Owner
- Metadata: Last Updated (ISO date), Owner, Status, Version

**الزام Bilingual:**
- انگلیسی: `name.md`
- فارسی: `name.fa.md`
- هر دو فایل باید لینک متقابل در بالا داشته باشند

مثال:
```markdown
[فارسی](<same-file>.fa.md)

# عنوان English
...محتوا...
```

و در .fa.md:
```markdown
[English](<same-file>.md)

# عنوان فارسی
...محتوا...
```

### مرحله 5: Commit با Pre-Commit Hook
```bash
git add .
git commit -m "docs: Update [service] documentation"
```

**Pre-Commit Hook بررسی می‌کند:**
✓ Version bump (اگر کد تغییر کرد)
✓ Documentation update (اگر کد تغییر کرد)
✓ Bilingual pairs موجود
✓ Metadata به‌روز شده (Last Updated, Owner)

اگر بررسی ناموفق، اصلاح و دوباره تلاش کنید.

**Commit Message Format:**
```
[type]: [subject]

[body explaining WHAT and WHY]

[footer with issues/breaking changes]
```

**انواع:**
- `feat`: Feature جدید
- `fix`: Bug fix
- `docs`: Documentation update
- `refactor`: Code refactoring
- `test`: Test additions
- `chore`: Build/config changes

### مرحله 6: Push و ایجاد MR
```bash
git push -u origin feature/your-feature
```

ایجاد Merge Request در GitLab.

### مرحله 7: تایید CI/CD
GitLab CI به‌طور خودکار اجرا می‌شود:

**مرحله 1: تایید**
- ✓ Version bump check
- ✓ Documentation update check
- ✓ Bilingual pair validation

**مرحله 2: Docs**
- ✓ اعتبارسنجی ممیزی مستندات
- ✓ Documentation audit

**مرحله 3: Merge-Check**
- ✓ Final validation summary

اگر هر بررسی ناموفق، MR نمی‌تواند merge شود.

### مرحله 8: بررسی و Merge
- تأیید کد review دریافت کنید
- تمام CI/CD checks موفق
- بر روی "Merge" در GitLab کلیک کنید

---

## FAQ

### س: اگر فقط مستندات را تغییر دهم؟
**ج:** نیاز به version bump نیست. CI/CD تغییر docs-only را تشخیص می‌دهد.

### س: می‌تونم version bump را skip کنم؟
**ج:** خیر. Pre-commit hook آن را نیاز می‌دهد. اگر ضروری، استفاده کنید `git commit --no-verify` (توصیه نمی‌شود).

### س: اگر نتونم Persian (.fa.md) بنویسم؟
**ج:** مستند کنید و translation را در PR description درخواست کنید. CI هشدار می‌دهد اما ممکن است با `--no-verify` برای تعمیرات ضروری اجازه دهد.

### س: چگونه بررسی ناموفق CI/CD را درست کنم؟
**ج:**
1. پیام خطا را در CI/CD logs بررسی کنید
2. محلی اصلاح کنید (version bump / docs)
3. Commit و Push دوباره
4. CI/CD به‌طور خودکار در push جدید اجرا می‌شود

### س: version کجا تعریف شده است؟
**ج:** بررسی کنید کدام فایل را تغییر دادید:
- Backend service → `<Service>/<Service>.Api/*.csproj`
- Frontend → `../corevia-nikplus-ui/package.json`
- محیط → `.env` یا `.env.example`

### س: مثال commit خوب؟
```
feat: Add customer search endpoint

- New endpoint: POST /v1/api/Customer/Search
- Supports pagination and filtering
- Updated service specs with contract
- Added integration tests
- Bumped CustomerService version 1.2.0 → 1.3.0

Closes #456

Breaking Change: Changed /v1/api/Customer/List signature
```

### س: bilingual pair چیست؟
**ج:** هر مستند قابل‌توجه باید در هر دو انگلیسی و فارسی وجود داشته باشد:
- `MyGuide.md` (انگلیسی)
- `MyGuide.fa.md` (فارسی)
- هر کدام در بالا به دیگری لینک می‌دهد

---

## نصب Pre-Commit Hook

راه‌اندازی اول:
```bash
bash scripts/setup-git-hooks.sh
```

این نصب می‌کند:
- `pre-commit`: Enforces version bump and docs
- `prepare-commit-msg`: Provides commit template

---

## پشتیبانی

- مسائل: در GitLab ایجاد کنید
- سؤالات: در کانال #engineering Slack بپرسید
- استانداردها: [docs/standards/DOCUMENTATION_STANDARD.md](./docs/standards/DOCUMENTATION_STANDARD.md) را ببینید

---

## سیاق تغییرات
- 2026-04-12: Contributing guide ایجاد شد با version + docs enforcement

## مالکیت
- Platform Engineering
- DevOps / CI/CD Team

## Purpose
توضیح مختصر منظور این سند.

## Scope
شامل: موارد اصلی
شامل نیست: موارد خارج

## Prerequisites
- مورد الزام اول

## Configuration
تفاصیل پیکربندی.

## Run
1. گام اول
2. گام دوم

## Validation
چگونه تایید کنید.

## Troubleshooting
مسائل رایج و راه‌حل.

## Change Log
- 2026-04-12: ایجاد اولیه

## Ownership
**Owners:** تیم

## Run / Usage

راهنمای اجرا و نحوه استفاده.
## Validation / Verification

فرآیند اعتبارسنجی و تصدیق.
