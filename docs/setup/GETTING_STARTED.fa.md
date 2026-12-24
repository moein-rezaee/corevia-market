[English](./GETTING_STARTED.md)

# شروع به کار - راه‌اندازی محل توسعه

آخرین به‌روزرسانی: 2026-04-12
مالک: Platform Engineering
وضعیت: فعال
نسخه: 1.0.0

## هدف
این راهنما به توسعه‌دهندگان کمک می‌کند تا پروژه کامل OnlineShop را به صورت محلی برای توسعه راه‌اندازی کنند.

## محدوده
- شبیه‌سازی و مقداردهی مخزن
- راه‌اندازی بک‌اند (.NET)
- راه‌اندازی فرانت‌اند (Vue 3 / Nuxt 3)
- راه‌اندازی زیرساخت (Docker Compose)
- مقداردهی اولیه پایگاه داده و Seeding
- اجرای سرویس‌ها محلی
- تایید و بررسی‌های سلامت

## پیش‌نیازها
- دانش اساسی خط فرمان
- Git نصب شده (`git --version`)
- حداقل 8GB RAM (16GB توصیه می‌شود)
- 20GB فضای خالی دیسک
- دسترسی اینترنت برای دانلود بسته‌ها

### نیازمندی‌های سیستم

**macOS:**
- Homebrew نصب شده
- macOS 12+

**Linux (Ubuntu 20.04+):**
- Apt یا مدیر بسته‌ای مشابه
- Docker و Docker Compose سازگار

**Windows 10/11:**
- WSL2 تنظیم شده (توصیه می‌شود)
- Docker Desktop نصب شده

## پیکربندی

### راه‌اندازی محیط
1. نصب ابزارهای مورد نیاز (جدول‌الدیو هر سیستم عامل)
2. شبیه‌سازی مخزن
3. کپی فایل‌های `.env.example` به `.env`
4. تنظیم مقادیر محلی در فایل‌های `.env`

### ابزارهای مورد نیاز
- **Git** (2.40+)
- **Docker** (20.10+) و **Docker Compose** (2.0+)
- **.NET SDK** (9.0+)
- **Node.js** (18.10+) با **npm** (9.0+)

## اجرا

### مرحله 1: شبیه‌سازی مخزن
```bash
git clone https://github.com/yourusername/OnlineShop.git
cd OnlineShop
```

### مرحله 2: نصب وابستگی‌های سیستم

**macOS:**
```bash
brew install docker node@18 dotnet-sdk@9
```

**Ubuntu/Debian:**
```bash
sudo apt update
sudo apt install docker.io docker-compose nodejs npm
sudo usermod -aG docker $USER
newgrp docker
```

**Windows (with WSL2):**
```powershell
# نصب Docker Desktop
# نصب .NET از https://dotnet.microsoft.com/download
# نصب Node.js از https://nodejs.org/
```

### مرحله 3: شروع زیرساخت (Docker Compose)
```bash
cd corevia-legacy
docker compose up -d
# منتظر باشید تا تمام سرویس‌ها سالم باشند (~2دقیقه)
docker compose ps
```

### مرحله 4: راه‌اندازی سرویس‌های بک‌اند
```bash
# بازگردی و ساخت تمام سرویس‌ها
dotnet build Corevia.sln

# اجرای مهاجرت پایگاه داده (در صورت لزوم)
# (دستورالعمل‌های مخصوص هر سرویس در README.md مربوطه)
```

### مرحله 5: راه‌اندازی فرانت‌اند
```bash
cd ../corevia-nikplus-ui
npm install
npm run dev
# فرانت‌اند باید در http://localhost:3000 در دسترس باشد
```

### مرحله 6: تایید همه چیز
```bash
# بررسی تمام سرویس‌ها درحال اجرا هستند
docker compose -f infrastructure/docker-compose.yml ps

# Gateway را تست کنید
curl -s http://localhost:5280/health | jq .

# فرانت‌اند را بررسی کنید
curl -s http://localhost:3000
```

## تایید

✅ **تمام سرویس‌ها سالم:**
```bash
docker compose -f infrastructure/docker-compose.yml ps
```

✅ **Gateway پاسخ می‌دهد:**
```bash
curl -s http://localhost:5280/health
```

✅ **فرانت‌اند درحال اجرا:**
```bash
curl -s http://localhost:3000 | grep -o "<title>.*</title>"
```

✅ **سرویس بک‌اند:**
```bash
# مثال: IdentityService
curl -s http://localhost:5270/health
```

## عیب‌یابی

### مشکلات Docker
- **شکست شروع کانتینر:** `docker logs <container_name>`
- **درگاه قبل از استفاده:** `sudo lsof -i :<port>` و kill فرآیند
- **فضای دیسک خارج:** `docker system prune -a --volumes`

### مشکلات (.NET) بک‌اند
- **ساخت ناموفق:** اطمینان حاصل کنید .NET 9 SDK: `dotnet --version`
- **اتصال پایگاه داده:** رشته اتصال را در `.env` بررسی کنید
- **مشکلات مهاجرت:** README.md مخصوص سرویس را ببینید

### مشکلات (Node.js) فرانت‌اند
- **npm نصب ناموفق:** سعی کنید `npm cache clean --force`
- **درگاه 3000 در حال استفاده:** در `nuxt.config.ts` تغییر دهید
- **بارگذاری مجدد گرم کار نمی‌کند:** محدود مراقب فایل را بررسی کنید: `ulimit -n`

### debugging عمومی
- بررسی کنید تمام فایل‌های `.env` از `.env.example` کپی شده‌اند
- اطمینان حاصل کنید Docker daemon درحال اجرا است: `docker ps`
- شبکه را بررسی کنید: `docker network ls` (باید `onlineshop_default` را داشته باشد)
- گزارش‌های سرویس را مرور کنید: `docker compose logs <service_name>`

## سیاق تغییرات
- 2026-04-12: راهنمای شروع ایجاد شد
- موارد راه‌اندازی مخصوص سرویس را درج کنید (باید به service README.md مراجعه کنید)

## مالکیت
- Platform Engineering
- تیم DevOps

## مراحل بعدی
- برای نمای کلی سیستم [../architecture/README.md](../architecture/README.md) را بخوانید
- برای راه‌اندازی مخصوص سرویس service README.md را بخوانید
- برای استانداردهای کدنویسی [../guidelines/README.md](../guidelines/README.md) را بخوانید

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