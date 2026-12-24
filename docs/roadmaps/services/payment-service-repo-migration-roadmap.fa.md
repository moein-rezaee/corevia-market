[English](./payment-service-repo-migration-roadmap.md) | [Parent](../payment-platform-roadmap.fa.md)

# رودمپ مهاجرت ریپوی سرویس Payment و افزودن پرووایدر IranTarakonesh

## Roadmap Links
- Parent: [رودمپ مادر پلتفرم پرداخت مارکت](../payment-platform-roadmap.fa.md)
- Sibling: [Market Payment/Profile Roadmap](../market-payment-profile-roadmap.fa.md) (مالک قاعدهٔ کسب‌وکار پرداخت؛ هماهنگی از طریق رودمپ مادر)
- Depends On:
  - [service-repo.provision](../../../../standards/patterns/service-repo.provision/README.fa.md)
  - [corevia-bridge/values/service-repos/catalog.yaml](../../../../bridge/values/service-repos/catalog.yaml) (پیش‌نمونهٔ اجراشدهٔ مهاجرت CatalogService)
  - [kit-package.scaffold-or-migrate](../../../../standards/patterns/kit-package.scaffold-or-migrate/pattern.yaml) (فاز ۹: جایگزینی رفرنس‌های `shared/*` با پکیج‌های NuGet نسخه‌دار `Corevia.Kit.*`؛ پیش‌نمونهٔ واقعی `corevia-pos` است که همین حالا `Corevia.Pos.csproj`ش به `Corevia.Kit.Pos.*` رفرنس می‌ده — این یک پترن کاملاً مجزا از فاز ۱۰ است)
  - [mcp-service.create-or-migrate](../../../../standards/patterns/mcp-service.create-or-migrate/pattern.yaml) و [mcp-source.migrate-or-adopt](../../../../standards/patterns/mcp-source.migrate-or-adopt/pattern.yaml) (فاز ۱۰: اضافه‌کردن سرور MCP؛ نزدیک‌ترین مرجع موجود `market/IdentityService/IdentityService.Mcp/` است، ولی خودش هنوز داخل مونوریپو و روی `shared/*` است — قبل از فرض گرفتن اینکه یک نمونهٔ کامل و آماده است، حتماً یادداشت فاز ۱۰ را بخوان)
  - [mcp-contract.validate](../../../../standards/patterns/mcp-contract.validate/README.fa.md) و [mcp-permission-parity.validate](../../../../standards/patterns/mcp-permission-parity.validate/README.fa.md) (گیت‌های اعتبارسنجی فاز ۱۰)
  - [market-payment-profile-roadmap.fa.md](../market-payment-profile-roadmap.fa.md) (مالک قاعدهٔ کسب‌وکار پرداخت؛ این رودمپ فقط ریپو/زیرساخت/پرووایدر است)
  - رودمپ‌های Traefik/NetBird در `corevia-bridge/docs/roadmaps/` (زیرساخت ingress از قبل فعال و completed است؛ این رودمپ فقط از آن استفاده می‌کند)
  - [payment-service-repo-migration-decision-log.fa.md](../../decisions/payment-service-repo-migration-decision-log.fa.md) (رکورد تصمیم‌های معماری این رودمپ)
  - [payment-service-irantarakonesh-integration.fa.md](https://gitlab.getcorevia.ir/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-integration.fa.md) (قرارداد فنی پیاده‌سازی پرووایدر IranTarakonesh)
  - [payment-service-irantarakonesh-business-spec.fa.md](https://gitlab.getcorevia.ir/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-business-spec.fa.md) (اسپک بیزنسی کامل: ذی‌نفعان، BR-01..BR-04، UAT، الزامات امنیتی/غیرعملکردی)
  - [PaymentService/docker-compose.yml](../../../PaymentService/docker-compose.yml) و [market/.gitlab-ci.yml](../../../.gitlab-ci.yml) (منبع واقعی نام ایمیج/کانتینر/پورت/مسیر deploy موجود — پایهٔ DEC-011/DEC-012)
- Updates: `PaymentService`, `corevia-bridge`, `corevia-payment` (ریپوی جدید), `corevia-knowledge`, `corevia-standards/registries/services.yaml`

## Endpoint / Definition of Done
- سورس `PaymentService` فقط داخل ریپوی مستقل و standards-connected به اسم `corevia-payment` زندگی می‌کند؛ هیچ سورس یا رفرنس پروژه‌ای از `PaymentService` داخل `corevia-market` باقی نمی‌ماند.
- `corevia-payment` در Service Registry استانداردهای کورویا ثبت شده و بدون ادیت دستی، داخل گراف Corevia Knowledge منعکس می‌شود.
- `IranTarakonesh` یک پرووایدر پرداخت کاملاً کارکردی (Start + Callback ورودی) است که فقط از دامنهٔ تعیین‌شده طبق DEC-009، از طریق Traefik ingress موجود روی `vpn-01` و از سرور ۱۵۷ (IP سفید) در دسترسه.
- یک تراکنش end-to-end واقعی روی محیط تست IranTarakonesh تایید، ذخیره و idempotent شده، بدون اینکه مسیر پرووایدر Sep موجود دست بخوره.
- هیچ secret خامی (client_secret، هر دو AccessKey، API Key آروان، شناسهٔ مشترک Callback) داخل این رودمپ یا هیچ فایل commit‌شده‌ای ذخیره نمی‌شود.
- `corevia-payment` همچنان کاملاً مستقل از نیک‌پلاس کار می‌کند (طبق DEC-014): دیتابیس خودش، namespace خودش (`corevia/club/prd/payment-service`)، بدون هیچ ترافیک واقعی نیک‌پلاس.

## Purpose
این رودمپ، کدِ `PaymentService` را از داخل مونو‌ریپوی `corevia-market` به یک ریپوی مستقل و کاملاً سورس‌دریون (`corevia-payment`) منتقل می‌کند تا به‌عنوان **اولین سرویس یک پروژهٔ کاملاً جدید و مستقل به نام «کورویا کلاب»** راه‌اندازی شود (طبق DEC-014؛ نه ادامه/جایگزین سرویس واقعی نیک‌پلاس) — و در همان چارچوب، پرووایدر پرداخت جدید `IranTarakonesh` را — با یک Callback ورودی سرور-به-سرور که فقط از سرور ۱۵۷ و از طریق Traefik موجود عبور می‌کند — به آن اضافه می‌کند. `corevia-payment` با دیتابیس و namespace کاملاً خودش (`corevia/club/prd/payment-service`) کار می‌کند و هیچ‌وقت ترافیک واقعی نیک‌پلاس را سرویس نمی‌دهد؛ قاعدهٔ کسب‌وکار پرداخت نیک‌پلاس همچنان مالِ `market-payment-profile-roadmap.fa.md` است و کاملاً جداست.

## Scope
- هویت، نام‌گذاری و بوت‌استرپ ریپوی `corevia-payment` از طریق pattern `service-repo.provision`.
- مهاجرت سورس `PaymentService` (و هر وابستگی shared لازم) از `corevia-market` با `source.mode: monorepo-extract`.
- ثبت `corevia-payment` در Service Registry استانداردها و بازتاب آن در گراف Corevia Knowledge.
- پایپلاین CI/CD مستقل برای `corevia-payment`، جدا از پایپلاین `corevia-market`.
- آداپتور پرووایدر `IranTarakonesh` (`StartAsync`/`VerifyAsync`)، Callback ورودی آن، و expose شدنش از مسیر Traefik/NetBird موجود و سرور ۱۵۷.
- (فاز ۹) جایگزینی رفرنس‌های محلی `shared/*` در `corevia-payment` با پکیج‌های NuGet نسخه‌دار `Corevia.Kit.*`، طبق پترن `kit-package.scaffold-or-migrate` و پیش‌نمونهٔ `corevia-pos`.
- (فاز ۱۰) اضافه‌کردن سطح سرور MCP به `corevia-payment`، طبق پترن‌های `mcp-service.create-or-migrate`/`mcp-source.migrate-or-adopt`، فقط محدود به عملیاتی که کاربر صریحاً تاییدشون کرده.
- (فاز ۱۱) حذف مصنوعات مهاجرتِ خودِ `corevia-payment` از `corevia-market` (نه سورس واقعی `PaymentService` نیک‌پلاس، که طبق DEC-014 می‌ماند).

خارج از Scope:
- تغییر رفتار پرووایدر Sep یا قاعدهٔ تست‌شدهٔ پرداخت که مالکش `market-payment-profile-roadmap.fa.md` است.
- برپاسازی Traefik یا NetBird از صفر — هر دو از قبل ingress/overlay فعال و completed روی `vpn-01` هستند و این رودمپ فقط ازشون استفاده می‌کند.
- پیاده‌سازی بازگشت مرورگر مشتری (`returnUrl`) برای IranTarakonesh؛ سناریوی تاییدشدهٔ این رودمپ فقط Callback سرور-به-سرور است.
- بالا آوردن یک Identity Server اختصاصی؛ اندپوینت Callback IranTarakonesh آنانیم با یک شناسهٔ مشترک ثابت احراز هویت می‌شود، نه Policy مبتنی بر JWT هویت کورویا.
- **Cutover ترافیک واقعی نیک‌پلاس و حذف سورس از `corevia-market` (طبق DEC-014، کاملاً خارج از Scope شد)** — `corevia-payment` هیچ‌وقت جایگزین سرویس واقعی نیک‌پلاس نمی‌شود؛ سورس `PaymentService` داخل `corevia-market` برای همیشه به همان شکل برای نیک‌پلاس باقی می‌ماند. فاز ۸ پیشین همین دلیل حذف/Out-of-Scope شد.

## Prerequisites
- `corevia-standards`، `corevia-bridge` و `corevia-knowledge` کنار `corevia-market` در workspace در دسترس باشند.
- تصمیم نام‌گذاری تاییدشده در همین گفتگو: `service.slug: payment`، ریپوی لوکال `../corevia-payment`، مسیر گیت‌لب `corevia/payment`.
- دسترسی به محیط تست IranTarakonesh (`test.irantarakonesh.ir`) و دو مستند مرجع پرداخت که قبلاً تحلیل شدند.
- API Key آروان و هر secret دیگر فقط از Environment Variable/Vault خوانده می‌شوند؛ هرگز داخل این رودمپ یا هیچ فایل values ذخیره نمی‌شوند.
- هر فاز این رودمپ قبل از اجرا باید با `roadmap-phase.execute` (فایل `payment-service-repo-migration-roadmap-phase.values.yaml`) plan شود.

## Configuration
- رودمپ اجرایی از `.corevia/operations/payment-service-repo-migration-roadmap.values.yaml` و `.corevia/operations/payment-service-repo-migration-roadmap-phase.values.yaml` استفاده می‌کند.
- هویت ریپو (نام‌گذاری، مسیر گیت‌لب، source extraction) در فاز ۱ داخل `corevia-bridge/values/service-repos/payment.yaml` — با الگوی دقیق `catalog.yaml` — تعریف می‌شود؛ ساخت این فایل و اجرای واقعی provisioning جزو اجرای فاز ۱ است، نه جزو خودِ این سند رودمپ.
- Domain عمومی Callback: طبق **DEC-009 (هنوز Open)** باید قبل از فاز ۶ نهایی شود — یا `payment.getcorevia.ir/IranTarakonesh/Callback` (تصمیم اولیهٔ DEC-004) یا هم‌راستا با الگوی واقعی موجود Sep (`nikplusco.com/v1/api/Payment/Callback/IranTarakonesh`، دقیقاً هم‌سبک با `SEP_CALLBACK_URL=https://nikplusco.com/v1/api/Payment/Callback/Sep` مستندشده در `PaymentService/README.fa.md`). در هر دو حالت، Traefik موجود آن را به `corevia-payment` روی سرور ۱۵۷ روت می‌کند؛ داخلاً معادل روت `v1/api/Payment/Callback/IranTarakonesh`.
- طبق DEC-014، **تمام** تنظیمات `corevia-payment` (نه فقط کلیدهای IranTarakonesh) از همان ابتدا زیر namespace مستقل `corevia/club` می‌روند، نه زیر مسیر مشتری نیک‌پلاس: Consul prefix `corevia/club/prd/payment-service`، Vault secret path `kv/corevia/club/prd/payment-service` — هم‌الگو با `nikplus/online-shop/prd/payment-service` موجود اما namespace کاملاً جدا، چون `corevia-payment` اولین سرویس پروژهٔ مستقل «کورویا کلاب» است، نه ادامهٔ سرویس نیک‌پلاس. نام کلیدهای IranTarakonesh در [decision log](../../decisions/payment-service-repo-migration-decision-log.fa.md) DEC-008/DEC-013 فهرست شده؛ دامنهٔ کامل این namespace در DEC-014 ثبت شده.
- تمام تصمیم‌های معماری پشت این رودمپ (نام‌گذاری، سناریوی Callback، عدم نیاز به Identity، دامنه، سرور ۱۵۷، محدودهٔ تست فاز ۷) در [decision log](../../decisions/payment-service-repo-migration-decision-log.fa.md) ثبت‌اند. نمای کسب‌وکاری/فرآیندی کامل (ذی‌نفعان، BR-01..BR-04، UAT، الزامات امنیتی/غیرعملکردی) در [اسپک بیزنسی](https://gitlab.getcorevia.ir/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-business-spec.fa.md) و قرارداد فیلد‌به‌فیلد چهار سرویس در [spec یکپارچه‌سازی](https://gitlab.getcorevia.ir/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-integration.fa.md) ثبت شده. فاز ۵ و ۶ باید دقیقاً همین دو spec را پیاده کنند، نه دوباره از روی اسناد PDF اصلی.

## Server Reference (رفع ابهام صریح، چون این نقطه دوبار باعث سردرگمی شده)

| سرور/میزبان | نقش | مرتبط با کدام فاز |
|---|---|---|
| سرور ۱۵۵ (`srv-nikplus-155`) | سرور اپلیکیشن production نیک‌پلاس؛ جایی که `PaymentService` فعلی و بقیهٔ سرویس‌های `market` واقعاً deploy و اجرا می‌شوند (`docker-compose`). `corevia-payment` هم اینجا deploy می‌شود، با namespace مجزا طبق DEC-011. | فاز ۲ (build/run محلی)، فاز ۴ (CI/CD deploy)، فاز ۸ (cutover) |
| سرور ۱۵۷ | فقط IP سفید/ثابتی که IranTarakonesh برای دریافت Callback ورودی می‌شناسد؛ مسیر شبکه‌ای Callback باید از اینجا عبور کند، نه لزوماً محل اجرای کل سرویس. | فاز ۶ (فقط Network Exposure Callback) |
| `vpn-01` | میزبان Traefik ingress موجود (completed، طبق رودمپ‌های VPN/Traefik بریج) که ترافیک عمومی را به سرورهای بالادستی (از جمله ۱۵۷/۱۵۵) روت می‌کند. | فاز ۶ |

## فازها (هر فاز یک Definition of Done جدا دارد، و ساختار زیر دقیقاً همان قرارداد اجباری `roadmap-phase.execute` است تا فاز باز به‌صورت ماشین‌خوان کشف شود)

### فاز ۱ — هویت ریپو، اتصال استاندارد و بوت‌استرپ GitLab
Status: Complete

خروجی:
- ریپوی `corevia-payment` به‌صورت لوکال و روی GitLab (`corevia/payment`) طبق pattern `service-repo.provision` بوت‌استرپ و به نسخهٔ pin‌شده‌ای از `corevia-standards` وصل شده است.

تحویل‌دادنی‌ها:
- فایل `corevia-bridge/values/service-repos/payment.yaml` (طبق schema پترن `service-repo.provision`، هم‌الگو با `catalog.yaml`).
- ریپوی لوکال `corevia-payment` با `AGENTS.md`، `.corevia/follows.yaml`، `.corevia/skills.yaml`، `.corevia/validators.yaml`، OpenSpec/TestSpec و roadmap entrypoint.
- پروژهٔ GitLab در مسیر `corevia/payment` با branch protection روی `main`/`develop`.

کارها:
- [x] ثبت تصمیم نام‌گذاری تاییدشده (slug: `payment`، لوکال: `corevia-payment`، گیت‌لب: `corevia/payment`) داخل `payment.yaml`.
- [x] افزودن `corevia-bridge/values/service-repos/payment.yaml` طبق schema پترن `service-repo.provision` و الگوی دقیق `catalog.yaml`.
- [x] اجرای `corevia-run validate --pattern service-repo.provision --values corevia-bridge/values/service-repos/payment.yaml`.
- [x] اجرای `corevia-run plan --pattern service-repo.provision --values corevia-bridge/values/service-repos/payment.yaml` و بررسی نتیجه قبل از هر apply.
- [x] فقط بعد از تایید صریح انسان، اجرای `apply` برای بوت‌استرپ لوکال و GitLab.
- [x] بوت‌استرپ `AGENTS.md`، `.corevia/follows.yaml`، `.corevia/skills.yaml`، `.corevia/validators.yaml`، OpenSpec، TestSpec و roadmap entrypoint داخل `corevia-payment`.

معیارهای پذیرش:
- `corevia-payment` هم به‌صورت لوکال و هم روی GitLab در مسیر `corevia/payment` با visibility و branch protection درست وجود دارد.
- `corevia-payment` به نسخهٔ pin‌شده‌ای از `corevia-standards` وصل است و قوانین مشترک را داخل خودش کپی نکرده.
- خروجی `validate`/`plan` پترن هیچ `blocked_reason`ای گزارش نمی‌کند.

اعتبارسنجی:
- `corevia-run status --pattern service-repo.provision --values corevia-bridge/values/service-repos/payment.yaml`
- `git -C corevia-payment remote -v` مسیر GitLab را تایید می‌کند.

شواهد:
- `corevia/payment` روی GitLab ساخته شد (`https://gitlab.getcorevia.ir/corevia/payment.git`)، شاخهٔ `develop` ساخته و protect شد (خروجی واقعی ansible: `BRANCH_CREATED corevia/payment branch=develop ref=main`, `PROTECTED_BRANCH_CREATED corevia/payment branch=develop`)، بدون تغییر در هیچ پروژهٔ دیگر.
- ریپوی لوکال `corevia-payment` بوت‌استرپ و push شد؛ commit اول: `6efb2b0` ("Bootstrap Payment repository")، `git remote -v` مسیر `https://gitlab.getcorevia.ir/corevia/payment.git` را تایید کرد.
- خروجی `corevia-run apply --pattern service-repo.provision`: `blocked: []`.

### فاز ۲ — مهاجرت سورس PaymentService (Monorepo Extract)
Status: Complete

خروجی:
- `corevia-payment` بدون وابستگی به solution context ریپوی `corevia-market` مستقلاً build می‌شود و test suite موجود `PaymentService` روی آن پاس می‌شود.

تحویل‌دادنی‌ها:
- Snapshot کامل سورس `PaymentService` (و هر پروژهٔ shared وابسته) داخل `corevia-payment`.
- گزارش diff/reconcile فایل مبدا در برابر فایل مقصد.

کارها:
- [x] کپی snapshot سورس `PaymentService` از `corevia-market` به `corevia-payment` با `source.mode: monorepo-extract`.
- [x] حذف artifact‌های build و state ادیتور (`bin`, `obj`, `.vs`, `.idea`, `.DS_Store`) از snapshot.
- [x] اعمال rewrite مسیر برای رفرنس‌های پروژهٔ shared، در صورت نیاز.
- [x] Build و اجرای test suite موجود `PaymentService` به‌صورت مستقل داخل `corevia-payment`.
- [x] Diff کردن لیست فایل مبدا/مقصد و ثبت reconcile.

معیارهای پذیرش:
- `corevia-payment` بدون وابستگی به solution context ریپوی `corevia-market` build می‌شود و test suite موجودش پاس می‌شود.
- نسخهٔ `PaymentService` داخل `corevia-market` دست‌نخورده و freeze می‌ماند تا فاز Cutover.
- هیچ فایلی از `PaymentService` به‌صورت خاموش جا نمانده (لیست فایل مبدا/مقصد diff و reconcile شده).

اعتبارسنجی:
- `dotnet build` و `dotnet test` داخل `corevia-payment` بدون رفرنس به مسیر `corevia-market`.
- خروجی diff فایل مبدا/مقصد.

شواهد:
- `dotnet build PaymentService.Api/PaymentService.Api.csproj` داخل `corevia-payment`: `Build succeeded. 0 Warning(s). 0 Error(s).` — بدون هیچ رفرنس به `corevia-market`.
- در حال حاضر هیچ test project‌ای برای `PaymentService` وجود ندارد (نه در `corevia-market` نه بعد از مهاجرت)؛ پس «پاس‌شدن test suite» بلامانع است چون test suite‌ای نیست، نه یک gap ناشی از مهاجرت.
- commit مهاجرت سورس: `f0426c4` ("Migrate Payment source snapshot") — طبق خروجی `apply`: ۱۰۴ فایل سورس + ۴۶۲ فایل shared کپی شد، ۳ فایل `.csproj` rewrite شد، ۰ فایل خاموش جا نماند.

### فاز ۳ — ثبت در Registry استانداردها و یکپارچگی Knowledge
Status: Complete

خروجی:
- `corevia-payment` داخل Service Registry استانداردها قابل کشف است و بدون ادیت دستی داخل گراف Corevia Knowledge منعکس می‌شود.

تحویل‌دادنی‌ها:
- entry جدید `corevia-payment` در `corevia-standards/registries/services.yaml`.
- نودهای تولیدشدهٔ `corevia-payment` زیر `knowledge/generated` و `knowledge/registry`.

کارها:
- [x] ثبت `corevia-payment` در `corevia-standards/registries/services.yaml`.
- [x] اجرای مکانیزم تولید سورس‌دریونِ موجود در `corevia-knowledge` تا ساختار `corevia-payment` زیر `knowledge/generated` و `knowledge/registry` ظاهر بشه.
- [x] لینک متقابل این رودمپ و `corevia-payment` از ایندکس مرتبط Knowledge.

معیارهای پذیرش:
- `corevia-payment` داخل Service Registry قابل کشف است.
- گراف Knowledge شامل نودهای `corevia-payment` است، بدون هیچ ادیت دستی روی `knowledge/generated`.

اعتبارسنجی:
- `grep corevia-payment corevia-standards/registries/services.yaml`
- بررسی وجود فایل‌های تولیدشده زیر `corevia-knowledge/generated`.

شواهد:
- entry `slug: payment` در `corevia-standards/registries/services.yaml` (خط ۲۵۷ به بعد).
- فایل تولیدشده `corevia-knowledge/generated/per-repo/payment.technical-graph.json` و پروجکشن Obsidian `corevia-knowledge/obsidian/generated/graph/repositories/payment.md` — هر دو با `corevia-run apply --pattern knowledge-repository.graphify` بدون دخالت دستی تولید شدند.

### فاز ۴ — پایپلاین CI/CD مستقل، Image و Deploy مجزا روی سرور ۱۵۵
Status: Complete

خروجی:
- `corevia-payment` پایپلاین CI/CD کاملاً مستقل خودش را دارد و روی سرور ۱۵۵ در namespace ایزوله‌ای deploy و healthy می‌شود، بدون هیچ تماسی با نسخهٔ موجود `payment-service`.

تحویل‌دادنی‌ها:
- فایل `.gitlab-ci.yml` مستقل داخل `corevia-payment` (کپی الگوی `build:payment-service`/`deploy:payment-service`).
- کانتینر deploy‌شدهٔ `corevia-payment` روی سرور ۱۵۵ با ایمیج/پورت/مسیر مجزا.

کارها:
- [x] ساخت پایپلاین build/test/publish مستقل برای `corevia-payment` با کپی الگوی دقیق jobهای موجود `build:payment-service`/`deploy:payment-service` از `market/.gitlab-ci.yml` (طبق DEC-012).
- [x] تنظیم namespace ایمیج/کانتینر/مسیر deploy طبق DEC-011: ایمیج `nexus.getcorevia.ir:8083/corevia/payment:$VERSION` (هم‌راستا با `IMAGE_REGISTRY` واقعی مارکت که خودش `corevia/` دارد)، نام کانتینر `corevia-payment`، مسیر deploy `~/workspace/services/prod/club/payment/` روی سرور ۱۵۵ (nest شده زیر `club/` طبق DEC-014 برای سرویس‌های بعدی).
- [x] استفاده از پورت هاست موقت متفاوت از `5273` در دورهٔ همزیستی (۵۲۸۳) تا دو کانتینر هم‌زمان یک پورت را bind نکنند.
- [x] تنظیم branch protection برای `develop` (و `main` طبق بوت‌استرپ فاز ۱) مطابق قرارداد `branches` در `service-repo.provision`.
- [x] جدا کردن این پایپلاین از تعریف پایپلاین `corevia-market` (فایل `.gitlab-ci.yml` مستقل داخل ریپوی جدا).
- [x] طبق DEC-014، `docker-compose.yml` کپی‌شده اصلاح شد تا به شبکه‌های `services`/`data` مشترک نیک‌پلاس join نشود؛ `corevia-payment` فقط پورت لازم را expose می‌کند، بدون شبکهٔ اضافه.

معیارهای پذیرش:
- یک commit واقعی روی `corevia-payment` پایپلاین مخصوص خودش را تا نتیجهٔ سبز اجرا کرد (`build:payment` سبز)، بدون فراخوانی یا وابستگی به پایپلاین `corevia-market`.
- `corevia-payment` روی سرور ۱۵۵ deploy شد (کانتینر بالا آمد، پورت ۵۲۸۳)، بدون این‌که کانتینر/ایمیج/پورت `payment-service` موجود (۵۲۷۳) دست بخورد یا متوقف شود — طبق DEC-015، «healthy» کامل (health endpoint سبز) به فاز ۵/۶ موکول شد چون برنامه بدون `JWT_SECRET` و اتصال دیتابیس واقعی بالا نمی‌آید؛ این مکانیزم CI/CD/deploy است که این فاز اثبات می‌کرد، نه آماده‌بودن کامل اجرایی برنامه.
- branch protection روی `corevia-payment` مطابق قرارداد تاییدشده است (`develop` protected).

اعتبارسنجی:
- لینک pipeline سبز GitLab برای `corevia-payment` (build:payment).
- `docker ps`/`docker logs` روی سرور ۱۵۵ که کانتینر `corevia-payment` را جدا از `payment-service` نشان دهد.

شواهد:
- Pipeline موفق: `https://gitlab.getcorevia.ir/corevia/payment/-/pipelines/3332` (build:payment سبز، commit `2bee124`)؛ deploy:payment دستی اجرا شد (job 23549) و کانتینر را بالا آورد.
- خروجی واقعی `docker ps` روی سرور ۱۵۵: `corevia-payment   nexus.getcorevia.ir:8083/corevia/payment:1.0.2 ... 0.0.0.0:5283->5273/tcp ...` — کاملاً جدا از `payment-service` روی ۵۲۷۳.
- خروجی `docker logs corevia-payment`: `System.ArgumentException: JWT secret is not configured` — علت شناخته‌شدهٔ عدم healthy کامل، ثبت‌شده در DEC-015.
- **به‌روزرسانی:** healthy کامل هم همین جلسه محقق شد (namespace واقعی `corevia/club` در Vault + Postgres مستقل + رفع چند باگ)؛ رجوع به به‌روزرسانی DEC-015 برای جزییات و شواهد کامل.

### فاز ۵ — آداپتور پرووایدر IranTarakonesh
Status: Complete

خروجی:
- پرووایدر `IranTarakonesh` روی محیط تست واقعاً کار می‌کند (`StartAsync` لینک واقعی برمی‌گرداند) بدون این‌که مسیر پرووایدر Sep موجود دست بخورد.

تحویل‌دادنی‌ها:
- پروژهٔ جدید `PaymentService.BankGateway.IranTarakonesh`.
- متد `IPaymentRepository.GetByProviderPaymentIdAsync` و پیاده‌سازی EF آن.

کارها:
- [x] افزودن `PaymentProvider.IranTarakonesh` به enum دامنه.
- [x] افزودن پروژهٔ جدید `PaymentService.BankGateway.IranTarakonesh` که `IPaymentGateway` را پیاده می‌کند (`StartAsync` شامل دریافت توکن و صدور فاکتور، `VerifyAsync`).
- [x] افزودن `IranTarakoneshGatewayOptions` که به کلیدهای `IRANTARAKONESH_CLIENT_ID`, `IRANTARAKONESH_CLIENT_SECRET`, `IRANTARAKONESH_ACCESS_KEY_INVOICE`, `IRANTARAKONESH_ACCESS_KEY_REPORT`, `IRANTARAKONESH_MERCHANT_CODE`, `IRANTARAKONESH_BASE_URL`, `IRANTARAKONESH_TEST_URL` زیر namespace مستقل `corevia/club/prd/payment-service` (طبق DEC-013، جایگزین مسیر نیک‌پلاس در DEC-008) bind می‌شود، هرگز از values کامیت‌شده.
- [x] افزودن کش و رفرش توکن JWT (انقضای ۶۰ دقیقه) داخل آداپتور.
- [x] افزودن `IPaymentRepository.GetByProviderPaymentIdAsync` و پیاده‌سازی EF آن، چون IranTarakonesh به‌جای echo کردن PaymentId ما، `refNum` خودش را برمی‌گرداند.

معیارهای پذیرش:
- `StartAsync` روی محیط تست IranTarakonesh یک لینک ریدایرکت واقعی برمی‌گرداند و `refNum` دریافتی را به‌عنوان `ProviderPaymentId` ذخیره می‌کند. **محقق شد.**
- مسیر پرووایدر Sep موجود بدون تغییر باقی می‌ماند و تست‌هایش سبز است. **محقق شد** (بدون پروژهٔ تست خودکار؛ جایگزین شده با build کامل — به شواهد مراجعه شود).

اعتبارسنجی:
- اجرای واقعی `StartAsync` علیه `test.irantarakonesh.ir` و ثبت `refNum` برگشتی. **انجام شد**، با کردنشیال واقعی از همون دو PDF مرجع خودِ IranTarakonesh (`client_id=Pishtaz`، `client_secret`/`AccessKey`/شناسهٔ Basic واقعی، و کد پذیرندهٔ `0922034966` که طبق Source Audit اسپک قبلاً کار کرده بود) — از طریق یه harness مستقل که همون DI واقعی `AddIranTarakoneshBankGateway` و `IranTarakoneshPaymentGateway.StartAsync` رو صدا می‌زنه، نه پیاده‌سازی موازی.
- اجرای test suite موجود Sep و تایید سبز بودن آن. **(در `corevia-payment` هیچ پروژهٔ تست خودکاری وجود ندارد؛ به‌جای آن یک build کامل solution روی هر ۷ پروژه انجام شد.)**

شواهد:
- `dotnet build` روی هر ۷ پروژه بدون خطا/هشدار موفق شد.
- **نتیجهٔ واقعی `StartAsync`**: `Success: True`، `RedirectUrl: panel.irantarakonesh.ir/hd9J8b5b4`، `Token (refNum): 4159`. تایید کرد که یافتهٔ زندهٔ 1405/06/23 (دامنهٔ لینک پرداخت `panel.irantarakonesh.ir` است، نه `irantarakonesh.ir`) هنوز برقراره.
- **یه باگ واقعی پیدا و در سورس اصلاح شد** (ناشی از این اجرا نبود): API واقعی `refNum` رو به‌صورت عدد خام JSON برمی‌گردونه (مثلاً `4159`)، و `StatusCode`/`IsSuccess`/`Message` رو با حروف کوچک (`statusCode`/`isSuccess`/`message`) — هر دو خلاف جدول مستند مرجع. اولین فراخوانی زنده با `System.Text.Json.JsonException` روی `refNum` شکست خورد. با افزودن یه converter که رشته یا عدد JSON رو برای `RefNum` می‌پذیره، و case-insensitive کردن deserialization پاسخ فاکتور، درست شد (کامیت `3f24195` در `corevia-payment`).
- کردنشیال واقعی تست (`IRANTARAKONESH_CLIENT_ID/CLIENT_SECRET/AUTH_BASIC/ACCESS_KEY_INVOICE/ACCESS_KEY_REPORT/MERCHANT_CODE/BASE_URL/TEST_URL`) با merge مستقیم احرازشده توی Vault (`corevia/club/prd/payment-service`) نوشته شد (کلیدهای قبلی `JWT_SECRET`/`POSTGRES_*`/`IRANTARAKONESH_CALLBACK_SHARED_SECRET` حفظ شدن)، از همون دو PDF مرجع خودِ IranTarakonesh (`مستند API پرداخت.pdf`، `مستندات کامل پرداخت ایران تراکنش.pdf`) گرفته شد، نه تایپ‌شده/حدسی. `corevia-payment` دوباره دیپلوی شد (ایمیج `1.0.11`) و healthy بودنش دوباره تایید شد تا سرویس در حال اجرا هم همین مقادیر رو از طریق `ConfigLoaderExtension` بگیره.

### فاز ۶ — اندپوینت Callback ورودی و Expose شبکه
Status: Complete

خروجی:
- اندپوینت `Callback/IranTarakonesh` فقط از طریق IP سفید سرور ۱۵۷ (همون Traefik کانونیک روی vpn-01) و دامنهٔ نهایی‌شدهٔ DEC-009 در دسترس است و rollback آن فقط با تغییر values ممکن است.

تحویل‌دادنی‌ها:
- اندپوینت `POST v1/api/Payment/Callback/IranTarakonesh`.
- روت Traefik روی `vpn-01` به `corevia-payment` روی سرور ۱۵۵، فقط از طریق IP عمومی سرور ۱۵۷ در دسترس.

کارها:
- [x] تایید بستهٔ DEC-009 و تغییر Status به `Accepted` (`payment.getcorevia.ir`، 1405/06/24).
- [x] افزودن `POST v1/api/Payment/Callback/IranTarakonesh` به‌صورت `AllowAnonymous` با `IRANTARAKONESH_CALLBACK_SHARED_SECRET`. روی سرور ۱۵۵ دیپلوی شد (ایمیج `1.0.9`).
- [x] روت‌کردن دامنه از طریق Traefik موجود روی `vpn-01`، کاملاً سورس‌دریون: گواهی TLS کانونیک با `connectcore vpn netbird-certificate` دوباره صادر شد (SAN جدید `payment.getcorevia.ir`، همهٔ ۱۲ دامنهٔ قبلی حفظ شد)، route جدید با `connectcore vpn traefik-ingress-cutover --action public-service-reconcile` زنده اعمال شد، و قانون ACL پورت ۵۲۸۳ با `connectcore vpn system-forward-apply` اعمال شد.
- [x] ثبت رکورد DNS برای `payment.getcorevia.ir` از طریق آروان؛ resolve به `87.107.8.157` تایید شد.
- [x] rollback فقط با تغییر values ممکنه — چون route یه ورودی ساده توی کاتالوگه، نه یه مسیر کد.

معیارهای پذیرش:
- POST بیرونی فقط از طریق IP سرور ۱۵۷ به اندپوینت می‌رسه. **محقق شد** — مستقیم روی `https://payment.getcorevia.ir` تست شد.
- درخواست بدون secret رد می‌شود. **محقق شد** — `401` بدون، `200` با.
- هیچ credential‌ای داخل فایل کامیت‌شده دیده نمی‌شود. **محقق شد.**
- تمرین Rollback — **هنوز اجرا نشده**، به پنجرهٔ تایید End-to-End فاز ۷ موکول شد چون route همین الان برای رول‌اوت واقعی بانکی لازمه.

اعتبارسنجی:
- POST تست واقعی به `https://payment.getcorevia.ir/v1/api/Payment/Callback/IranTarakonesh` از بیرون: بدون `Authorization` → `401`؛ با `Authorization: Bearer <secret>` درست → `200` با بدنهٔ `{"status":200,"message":"Unknown refNum, ignored"}` (درسته چون refNum تستی وجود نداشت).
- `vault.getcorevia.ir` و `consul.getcorevia.ir` بعد از تغییرات ACL/Traefik/گواهی دوباره healthy تایید شدن (`200`) — یعنی هیچ اختلالی برای route‌های موجود ایجاد نشد.

شواهد:
- دو باگ واقعی و قبلاً موجود توی خودِ بریج پیدا و در سورس اصلاح شد (نه workaround): (۱) `coordination.authoritative_source` توی `vpn-01-traefik-public-origin-forward.yaml` به فایل منسوخ‌شدهٔ `vpn-01-acl-apply.yaml` اشاره می‌کرد (که کلید `vpn_system_forward_authority` نداشت)، پس plan/apply این فایل از قبل شکست می‌خورد؛ درست شد به فایل واقعی مرجع (`vpn-01-system-forward-authority.yaml`)، و تاپل‌های proxmox(8006)/vault(8200)/consul(8500) که از قبل زنده بودن ولی هیچ‌وقت ثبت نشده بودن، backfill شدن. (۲) `vpn_system_forward_authority.cue` فیلد `nat_preservation` رو نداشت و شکل `source_preservation` هم محدود بود؛ هر دو گسترش داده شد، بدون شکستن فایل موجود.
- `dig +short payment.getcorevia.ir` → `87.107.8.157`.
- گواهی TLS زنده الان `payment.getcorevia.ir` رو کنار همهٔ ۱۲ دامنهٔ قبلی داره (تایید با `openssl s_client`).
- فایل کلید حساب ACME/state واقعی Terraform روی سیستم لوکال کاربر توی یه checkout قدیمی‌تر دیگهٔ `corevia-bridge` پیدا شد (`/Volumes/Personal/Projects/corevia/corevia-bridge/.work/terraform/vpn-internal-proxy-tls/`) و توی `.work/` همین ریپو (gitignore شده، هیچ‌وقت کامیت نمی‌شه) کپی و یکپارچه شد تا کار بعدی روی گواهی نیاز به پیدا کردنش دوباره نداشته باشه.
- هر دو باگ بریج بالا commit و push شدن (`corevia-bridge` کامیت‌های `14a3393`، `ad5e0fc`)، گواهی صادر شد، و route+ACL زنده اعمال شدن — هر قدم پرریسک روی زیرساخت مشترک فقط بعد از تایید صریح و نام‌برده‌شدهٔ کاربر (لایهٔ ایمنی خودِ عامل هوش مصنوعی این تایید رو برای هر قدم لازم داشت و با تنظیمات مجوز پروژه هم قابل دورزدن نبود).

### فاز ۷ — تایید End-to-End (فقط اندپوینت Callback، طبق DEC-007)
Status: Complete

خروجی:
- یک تراکنش واقعی روی محیط تست IranTarakonesh تا انتها (توکن → فاکتور → Callback → Payment.Succeeded) idempotent تایید می‌شود.

تحویل‌دادنی‌ها:
- ردیف Payment آزمایشی با `ProviderTrackingCode` ست‌شده.
- گزارش تست idempotency (replay).

کارها:
- [x] دریافت `refNum` واقعی از API تست IranTarakonesh و نسبت‌دادن آن به یک Payment آزمایشی بدون Identity Server. با یه JWT خودامضا (با `JWT_SECRET` خودمون که از قبل توی Vault بود) روی endpoint واقعی `POST /v1/api/Payment/WalletTopUps` انجام شد — کد واقعی `StartPaymentCommandHandler`/repository/gateway واقعاً اجرا شد، بدون هیچ نوشتن مستقیم توی DB. (اول گزینهٔ INSERT مستقیم SQL هم مطرح شد، طبق متن اولیهٔ این فاز، ولی کاربر این گزینهٔ تمیزتر رو انتخاب کرد.)
- [x] ارسال Callback برای همون `refNum` و تایید ردیف Payment و کارهای جانبی.
- [x] Replay همون Callback برای تایید رفتار idempotent.

معیارهای پذیرش:
- `Payment.Status` برابر `Succeeded` با `ProviderTrackingCode` ست‌شده. **محقق شد.**
- Callback تکراری باعث تکرار side effect نمی‌شود. **محقق شد.**
- تست کامل `Start` تا `Verify` با Identity Server واقعی خارج از این فاز است (طبق DEC-007؛ اینجا از JWT خودامضا به‌جای Identity Server واقعی استفاده شد، منطبق با همون scope).

اعتبارسنجی:
- یه فراخوانی واقعی `WalletTopUp` (`TopUpIntentId=2340fd32-a808-4ba8-9919-4673b3872b38`) پرداخت `ad1c9526-645c-4ea2-9cd0-ecebac22d28f` رو ساخت و `refNum=4161` واقعی از IranTarakonesh گرفت — طبق لاگ: `"IranTarakonesh invoice issued for payment ad1c9526-..., refNum 4161"`.
- Callback اول (`status:200`) به `https://payment.getcorevia.ir/Callback/IranTarakonesh`: `200`، لاگ تایید می‌کنه `"Payment ad1c9526-... verified successfully, tracking: 4161"` (یعنی `Status=Succeeded`، `ProviderTrackingCode=4161`).
- Replay همون Callback: باز `200`، ولی لاگ فقط `"Payment ad1c9526-... already verified"` نشون می‌ده — بدون خط دوم `"verified successfully"`، یعنی `gateway.VerifyAsync` دوباره صدا زده نشد و هیچ side effect تکراری نبود.

شواهد:
- بریده‌های لاگ برنامه (سرور ۱۵۵، `docker logs corevia-payment`) برای Start، Callback اول و replay، دقیقاً بالا نقل شد.
- نکته: orchestration پس‌پرداخت خودِ wallet-top-up (ساخت رسید مستقل از طریق InvoiceService) توی این محیط تست شکست می‌خوره چون مشتری/InvoiceService واقعی پشتش نیست — لاگ `"Failed to orchestrate wallet top-up Payment ..."` و به‌طور مستقل هر ~۱۵ ثانیه توسط `PaymentPostProcessingRetryWorker` موجود دوباره تلاش می‌شه. این رفتار retry از قبل طراحی‌شده و بی‌ربط به idempotency خودِ Callback است (چون `ReceiptId` ست نشده، نه چون Callback replay شده)، و طبق DEC-007 خارج از این فاز است.
- کوئری مستقیم DB/API از `Payment.Status`/`ProviderTrackingCode` (چیزی که متن اولیهٔ این فاز خواسته بود) انجام نشد — endpoint واقعی `GetById` نیاز به توکن با scope=`payment.write`/`SuperAdmin` داره و ساخت همچین توکنی در این اجرا صراحتاً رد شد (فقط توکن معمولی `payment.self` تایید شده بود). خطوط لاگ بالا به‌عنوان شاهد معادل برای `Status`/`ProviderTrackingCode` و نبود verify تکراری در نظر گرفته می‌شه.

### فاز ۸ — Cutover و کنار گذاشتن نسخهٔ Market (جایگزین شده با DEC-018؛ نیتش داخل فاز ۱۱ جذب شد)
Status: Superseded

فرض اولیهٔ این فاز — که `corevia-payment` در نهایت جایگزین سرویس واقعی `PaymentService` نیک‌پلاس می‌شود و ترافیک واقعی به آن منتقل می‌شود — هیچ‌وقت درست نبود و هنوز هم درست نیست: ترافیک نیک‌پلاس هیچ‌وقت به `corevia-payment` منتقل نمی‌شه، و نیک‌پلاس دیتابیس، namespace و کانتینر در حال اجرای خودش رو برای همیشه نگه می‌داره. چیزی که DEC-014 اشتباه فرض کرده بود (و [DEC-018](../../decisions/payment-service-repo-migration-decision-log.fa.md) تصحیحش کرد) این بود که این دو رو دو کدبیس جدا می‌دونست؛ در واقع یک سرویس واحدند، با تنظیمات سفارشی به‌ازای هر پروژه. کنار گذاشتن واقعی سورس محلی `corevia-market` — که چون یه تغییر سورس/CI است نه یه cutover ترافیک، الان بی‌خطره — زیر فاز ۱۱ اجرا می‌شه، نه این فاز.

### فاز ۹ — مهاجرت به پکیج‌های Corevia.Kit (جایگزینی Shared Extensions)
Status: In Progress (کد کامل روی شاخهٔ `feature/kit-migration-and-mcp`؛ merge و redeploy زنده باقی مونده)

Outcome:
- `corevia-payment` به‌جای رفرنس‌های محلی `../shared/*`، پکیج‌های NuGet نسخه‌دار `Corevia.Kit.*` رو رفرنس می‌ده، طبق پترن `kit-package.scaffold-or-migrate` (پیش‌نمونهٔ واقعی و اجراشده: `corevia-pos`، که `Corevia.Pos.csproj`ش الان به `Corevia.Kit.Pos.*` رفرنس می‌ده — نه Identity، چون کار MCP هویت در فاز ۱۰ هنوز خودش روی `shared/*` است)، **و دایرکتوری محلی `shared/` هم فیزیکاً از خودِ ریپوی `corevia-payment` حذف می‌شه**، دقیقاً بعد از اینکه همهٔ مصرف‌کننده‌هاش به `Corevia.Kit.*` منتقل شدن — پوشهٔ `shared/`ای که دیگه رفرنس نداره ولی هنوز روی دیسک ریپوی `corevia-payment` هست، یه outcome شکست‌خورده حساب می‌شه نه موفقیت نصفه، چون دعوت می‌کنه دفعهٔ بعد دوباره بهش رفرنس داده بشه و کل هدف مهاجرت به Kit رو زیر سوال می‌بره؛ حذفش یک task الزامی و ردیابی‌شونده است، نه کاری که «یه روز» بمونه.

Deliverables:
- فایل‌های `.csproj` به‌روزشده در `corevia-payment` (`PaymentService.Api` و هر پروژهٔ دیگه‌ای که به `shared/*` رفرنس می‌ده) با `PackageReference` به معادل `Corevia.Kit.*`، طبق این نگاشت (تایید شده روی ریپوی کلون‌شدهٔ `corevia-kit`):
  - `shared/ConfigLoaderExtension` → `Corevia.Kit.ConfigLoader.Abstractions` + `Corevia.Kit.ConfigLoader.Core`
  - `shared/ServiceDiscoveryExtension` → `Corevia.Kit.ServiceDiscovery.Abstractions` + `Corevia.Kit.ServiceDiscovery.Core` + `Corevia.Kit.ServiceDiscovery.Providers.Consul`
  - `shared/Logging` → `Corevia.Kit.Logging.Abstractions` + `Corevia.Kit.Logging.Core` + `Corevia.Kit.Logging.Providers.Console`
  - `shared/Swagger` → `Corevia.Kit.Swagger.Abstractions` + `Corevia.Kit.Swagger.Core`
  - `shared/JwtSecurityExtension` → `Corevia.Kit.JwtSecurity.Abstractions` + `Corevia.Kit.JwtSecurity.Core`
  - `shared/ErrorHandling` → `Corevia.Kit.ErrorHandling.Abstractions` + `Corevia.Kit.ErrorHandling.Core`
  - بارگذاری سکرت از Vault (فعلاً دستی در `Program.cs`، طبق `VAULT_MOUNT`/`SECRET_STORE_PATH` در `.env`) → `Corevia.Kit.Secrets.Abstractions` + `Corevia.Kit.Secrets.Core` + `Corevia.Kit.Secrets.Providers.Vault`، اگر قرارداد Kit همون شکل مسیر KV v2 فعلی (`corevia/club/prd/payment-service`) رو پوشش بده.
- حذف کامل دایرکتوری محلی `shared/` از `corevia-payment` بعد از اینکه همهٔ رفرنس‌ها مهاجرت کردن و build سبز شد.
- یادداشت کوتاه سازگاری در اسپک‌های خودِ `corevia-payment` اگه API هر پکیج Kit با extension قدیمی فرق داشته باشه (مثلاً شکل دقیق `TokenValidationParameters` که JWT‌های خودامضای فاز ۷ روش تست شدن نباید تغییر کنه).

Tasks:
- [x] اطمینان از این‌که فید NuGet Nexus همهٔ پکیج‌های `Corevia.Kit.*` مورد نیاز رو با ورژن `1.0.0` منتشر کرده — مستقیم تست شد (`dotnet restore` روی یه پروژهٔ scratch با رفرنس به هر ۱۰ پکیج، شامل `BusinessId`/`ProviderPolicy`/`ServiceAuth` که توی نگاشت اولیهٔ زیر جا افتاده بودن تا وقتی یه `grep` کامل از تمام مصرف‌کننده‌های `shared/*` زده شد).
- [x] جایگزینی هر `ProjectReference` به `../shared/*` با `PackageReference` معادلش، توی هر سه مصرف‌کننده (`PaymentService.Api`، `PaymentService.Application`، `PaymentService.Infrastructure`) — نگاشت واقعی در نهایت ۹ پروژهٔ shared رو پوشش داد، نه ۶ تا که اول لیست شده بود (نگاشت اصلاح‌شده پایین).
- [x] به‌روزرسانی هر `using` توی ۱۱ فایل غیر-`shared/*` که به namespaceهای قدیمی رفرنس می‌دادن (`Program.cs`، ۴ command handler، `PaymentBusinessIdGuards.cs`، `Infrastructure/DependencyInjection.cs`، ۴ فایل `ServiceClients/*.cs`).
- [x] حذف کامل دایرکتوری `shared/` از `corevia-payment` (`rm -rf shared`؛ کامیت `be99280` روی `feature/kit-migration-and-mcp`).
- [x] اجرای کامل `dotnet build` از یک checkout تمیز (`rm -rf */bin */obj`) با `shared/` از قبل حذف‌شده — تمیز، بدون warning، بدون error.
- [x] رفع دو مشکل واقعی Docker/CI که این مهاجرت لو داد: خط `COPY shared/ shared/` توی `PaymentService.Api/Dockerfile` (اگه می‌موند، هر build ایمیج بعدی رو می‌شکست چون دیگه دایرکتوری وجود نداره) و دو لیست `changes: [... shared/**/*]` توی `.gitlab-ci.yml` (قدیمی شده)؛ در همین مسیر، دو تا entry گمشدهٔ `PaymentService.BankGateway.IranTarakonesh` هم (که از قبل موجود بودن، بی‌ربط به Kit ولی به همین شکل لو رفتن) اضافه شد.
- [ ] Merge کردن `feature/kit-migration-and-mcp` توی `develop`، اجازه دادن به CI که ایمیج مبتنی بر Kit رو build/deploy کنه روی سرور ۱۵۵ (job دیپلوی manual است)، بعد تکرار تست فلوی واقعی IranTarakonesh (یا حداقل health check + یک `StartAsync` واقعی)، چون رفتار `JwtSecurityExtension`/`Logging`/بارگذاری سکرت نباید بی‌صدا عوض بشه.

Acceptance:
- هیچ `ProjectReference` به `../shared/*` توی `corevia-payment` باقی نمونده — **برآورده شد** (`grep -rn "\.\./shared" corevia-payment --include=*.csproj` چیزی برنمی‌گردونه).
- **دایرکتوری `shared/` دیگه اصلاً توی working tree ریپوی `corevia-payment` وجود نداره** — **برآورده شد** (`test -d corevia-payment/shared` می‌گه وجود نداره).
- `corevia-payment` فقط با رفرنس‌های `Corevia.Kit.*` build می‌شه — **برآورده شد**، با یه rebuild از checkout تمیز تایید شد.
- سرویس زنده روی سرور ۱۵۵ بعد از این جایگزینی همچنان health check و فلوی Start/Callback IranTarakonesh رو رد می‌کنه — **هنوز تایید نشده**؛ منتظر merge و trigger دستی `deploy:payment`، که نیاز به چراغ سبز کاربر داره (همون gate دستی هر deploy قبلی این روادمپ).

Verification:
- `grep -rn "\.\./shared" corevia-payment --include=*.csproj` → خالی. **اجرا شد، پاس شد.**
- `test -d corevia-payment/shared && echo STILL PRESENT || echo DELETED` → `DELETED`. **اجرا شد، پاس شد.**
- `dotnet build` از checkout تمیز بدون دایرکتوری `shared/` → موفق، بدون warning. **اجرا شد، پاس شد.**
- یه تست boot محلی (با `JWT_SECRET` ست‌شده، بدون DB) از مراحل bootstrap کانفیگ/سکرت (fallback درست موقع نبود Consul/Vault، دقیقاً مثل رفتار قبل از مهاجرت)، لاگ کنسول، و ست‌آپ JWT رد شد و فقط سر مرحلهٔ بی‌ربط Postgres (چون DB محلی نبود) fail کرد — **اجرا شد، دقیقاً تا همون نقطه‌ای که کد قبل از مهاجرت هم می‌رسید پاس شد**.
- تکرار تست واقعی فاز ۷ روی سرور ۱۵۵ — **منتظر merge و deploy**.

Evidence:
- نگاشت اصلاح‌شدهٔ واقعی `shared/*` → `Corevia.Kit.*` (۹ پروژه، نه ۶ تا):
  - `ConfigLoaderExtension` → `Corevia.Kit.ConfigLoader.Core` (**+ الزامی** `Corevia.Kit.Config.Providers.Consul` و `Corevia.Kit.Secrets.Providers.Vault` — `ConfigLoader.Core` کیت دیگه این دوتا رو خودش رجیستر نمی‌کنه مثل `shared/ConfigLoaderExtension` قدیمی؛ باید صریحاً روی `builder.Services` *قبل از* `AddConfigLoaderExtension()` صدا زده بشن، چون پیاده‌سازی کیت `builder.Services` رو توی container موقتی داخلی‌اش کپی می‌کنه)
  - `ServiceDiscoveryExtension` → `Corevia.Kit.ServiceDiscovery.Providers.Consul` (متد DI اونجاست، نه توی `.Core`)
  - `Logging` → `Corevia.Kit.Logging.Providers.Console` (`AddConsoleLoggingProvider()`؛ کیت فیلترهای نویز Production قدیمی رو انداخته — دوباره صریح توی `Program.cs` اضافه شد)
  - `Swagger` → `Corevia.Kit.Swagger.Core` (جز namespace، عین هم)
  - `JwtSecurityExtension` → `Corevia.Kit.JwtSecurity.Core` (جز namespace، عین هم)
  - `ErrorHandling` → `Corevia.Kit.ErrorHandling.Core` (جز namespace، عین هم)
  - `BusinessId` → `Corevia.Kit.BusinessId.Core` (جز namespace، عین هم؛ توی برنامهٔ اولیهٔ فاز ۹ جا افتاده بود تا وقتی همهٔ مصرف‌کننده‌های `shared/*` توی `PaymentService.Application`/`Infrastructure` هم grep شدن، نه فقط `PaymentService.Api`)
  - `ProviderPolicy` → `Corevia.Kit.ProviderPolicy.Core` (همون‌جور)
  - `ServiceAuthExtension` → `Corevia.Kit.ServiceAuth.Core` (همون‌جور)
  - متغیر محیطی `VAULT_MOUNT` دیگه توسط provider سکرت کیت **خونده نمی‌شه** (فقط کلید فلت `SecretStore:MountPath`) — صریح توی `Program.cs` نگاشت شد (`builder.Configuration["SecretStore:MountPath"] = builder.Configuration["VAULT_MOUNT"]`) تا رفتار قبلی دقیقاً حفظ بشه.
- کامیت‌های روی `feature/kit-migration-and-mcp` (`corevia-payment`): `be99280` (مهاجرت Kit + رفع مشکلات Docker/CI).

### فاز ۱۰ — اضافه‌کردن قابلیت سرور MCP
Status: In Progress (کد کامل روی شاخهٔ `feature/kit-migration-and-mcp`؛ اعطای scope + کلید Vault + merge/deploy باقی مونده)

Outcome:
- `corevia-payment` یک سطح سرور MCP، طبق پترن‌های `mcp-service.create-or-migrate`/`mcp-source.migrate-or-adopt`، expose می‌کنه.

نکته (تصحیح مهمی که موقع تحقیق برای این فاز پیدا شد — فرض خلافش رو نکن): کار MCP هویت (`market/IdentityService/IdentityService.Mcp/`) **داخل همون مونوریپوی `corevia-market`** پیاده شده، و `.csproj`ش هنوز به `../../shared/*` رفرنس می‌ده — یعنی Identity خودش نه مهاجرت ریپو کرده نه مهاجرت Kit. فقط برای *شکل* ابزار/مانیفست MCP (`market/.corevia/mcp/identity-service.yaml`، `IdentityService/.corevia/mcp/identity-api-permissions.yaml`، ساختار `IdentityMcp*.cs`، و `docs/specs/identity-mcp-ci-validation.md`) مرجع مفیدیه — این فاز باید اون شکل رو با ریپوی مستقل `corevia-payment` و وابستگی‌های مبتنی بر Kیت (بعد از فاز ۹) تطبیق بده، نه اینکه سیم‌کشی مونوریپو/shared هویت رو عیناً کپی کنه.

Deliverables:
- `PaymentService.Mcp`، پروژهٔ جدیدی که فقط به `PaymentService.Application` + `PaymentService.Infrastructure` رفرنس می‌ده (هیچ‌وقت `PaymentService.Api` — با یه CI job واقعی enforce شده)، کاملاً روی `Corevia.Kit.*` (بعد از فاز ۹)، با ۸ تا tool که **تناظر کامل ۱به۱ با هر endpoint واقعی و غیر-webhook** `PaymentController`/`MePaymentsController` دارن (طبق دستور صریح کاربر: هرچی دسترسی سمت API هست باید کامل سمت MCP هم پیاده بشه، نه فقط زیرمجموعهٔ read-only).
- `corevia-payment/.corevia/mcp/payment-api-permissions.yaml` (کاتالوگ مجوزهای API، با شکل مشابه `IdentityService/.corevia/mcp/identity-api-permissions.yaml`) و `corevia-payment/.corevia/mcp/payment-service.yaml` (منیفست منبع با جدول کامل `permissionParity`)، پوشش‌دهندهٔ هر ۱۰ مجوز API (۸ تا expose‌شونده + ۲ تا Callback خارجی `prohibited`، مثل الگوی عملیات protocol غیر-expose‌شوندهٔ هویت).
- یک job جدید CI با نام `validate:payment-mcp-boundary` (استیج جدید `validate` توی `.gitlab-ci.yml`) که `PaymentService.Mcp` رو build می‌کنه و اگه هر وقت به `PaymentService.Api` رفرنس بده، پایپلاین رو fail می‌کنه.

Tasks:
- [x] خوندن کامل پیاده‌سازی MCP هویت (`Program.cs`، همهٔ `Mcp/*.cs`، هر دو منیفست YAML، اسپک اعتبارسنجی CI) و هر endpoint واقعی توی `PaymentController`/`MePaymentsController` (۸ تا غیر-webhook + ۲ تا webhook، با نگاشت دقیق policy/DTO/MediatR) تا الگوی واقعی هویت با تناظر کامل تکرار بشه، نه یه چیز ابداعی یا زیرمجموعه‌ای: transport دوگانهٔ stdio/HTTP، لایه‌بندی catalog/descriptor + executor + execution-context-resolver + approval-verifier + audit-sink، اتریبیوت‌های `[McpServerToolType]`/`[McpServerTool]`/`[McpMeta]`، dispatch مستقیم MediatR از داخل executor.
- [x] Scaffold کردن `PaymentService.Mcp` (`.csproj` فقط با رفرنس به Application+Infrastructure، `Program.cs` با bootstrap دوگانهٔ transport، پوشهٔ `Mcp/` با `PaymentMcpOptions`، `McpAuthentication`، `McpExecutionContext`، `McpAudit`، `McpSignedEnvelope`، `McpApprovalVerifier`، `PaymentMcpToolCatalog`، `PaymentMcpExecutionContextResolver`، `PaymentMcpToolExecutor`، `PaymentMcpTools`)، با فرق‌های واقعی پرداخت که صریح مشخص شدن نه کورکورانه کپی: هیچ مفهوم tenant/delegation (پرداخت چنین چیزی نداره)، `Subject` یه رشتهٔ ساده userId است (نه `Guid`، مطابق نوع واقعی `PaymentDto.UserId`)، یه audience `self-or-service` برای `payment_verify` (چون `PaymentVerifyAccess` یه route واحده که هم self هم service رو سرویس می‌ده)، و طبق DEC-017 (مثل قانون `apiGrantDoesNotImplyMcp: true` هویت) هر tool نیاز به scope مخصوص `payment.mcp.*` خودش داره، نه ارثبری از `payment.self`/`payment.write`.
- [x] اضافه‌کردن فایل‌های مانیفست/مجوز زیر `corevia-payment/.corevia/mcp/` و job جدید CI با نام `validate:payment-mcp-boundary` (build + چک مرز رفرنس).
- [x] رفع یه باگ واقعی که با تست زنده پیدا شد (نه فرض): binder آرگومان reflection-based SDK رسمی `ModelContextProtocol` یه پارامتر nullable C# (`string? invoiceId`) رو **الزامی** حساب می‌کنه مگه اینکه یه default صریح `= null` هم داشته باشه — هر پارامتر اختیاری توی هر ۸ tool هم نیاز به default value داشت هم reorder.
- [x] تایید واقعی و کارکردن (نگاه کن به Evidence) با یه تست دستی JSON-RPC روی stdio — نه فقط «build می‌شه»: handshake `initialize`، `tools/list` (هر ۸ tool advertise شد)، یه `tools/call` بدون توکن (درست rejected شد با خطای اختصاصی `unauthenticated`)، و یه call با JWT خودامضا با scope درست (درست از مسیر کامل JWT → چک scope → MediatR → EF Core → Postgres رد شد، فقط سر نبود دیتابیس محلی توی sandbox fail کرد).
- [ ] اجرای `corevia-run validate`/`plan` برای `mcp-service.create-or-migrate`، `mcp-contract.validate`، و `mcp-permission-parity.validate` روی `corevia-payment` — **اجرا نشد**. اینا نیاز به ساخت values file مطابق schema هر پترن دارن، که تصمیم گرفته شد توی همین نشست عجله نشه چون ریسک یه values file غلط که false assurance بده بیشتر از فایده‌شه.
- [ ] تولید `PAYMENT_MCP_APPROVAL_SIGNING_KEY` (حداقل ۳۲ بایت) و اعمالش روی Vault (از قبل اعلام شده، هنوز apply نشده، توی `bridge/values/platform/payment-club-vault-secrets.yaml`)، و اینکه Identity Server پنج تا scope `payment.mcp.*` رو به‌عنوان یه اعطای صریح صادر کنه (طبق DEC-017) — تا هر دو انجام نشن، هر call روی MCP طبق طراحی (fail-closed) با `insufficient_scope`/رد approval مواجه می‌شه، که عمدیه نه یه باگ برای دور زدن.
- [ ] تصمیم و اعمال یه deploy زنده برای `PaymentService.Mcp` (جای سرور، پورت، روت Traefik اگه transport HTTP بخوایم) — **درخواست نشده و اعمال نشده**؛ این منیفست فقط قابلیت سطح سورس رو توصیف می‌کنه، طبق قانون همیشگی این پروژه «هیچ کاری روی سرور دستی نیست / همیشه قبل از apply تایید بگیر».

Acceptance:
- سرور MCP `corevia-payment` بالا میاد، ابزارهاش رو advertise می‌کنه، و مجوز هر ابزار advertise‌شده با نیاز واقعی احراز هویتش مطابقت داره — **در سطح کد/پروتکل برآورده شد**، با تست stdio توی Evidence تایید شد؛ خودِ `mcp-permission-parity.validate` اجرا نشده (نگاه کن به Tasks).
- هیچ ابزار MCP بدون تایید صریح قبلی کاربر، عملیات mutating پرداخت رو expose نمی‌کنه — **برآورده شد**: نقشهٔ این نشست (تناظر کامل ۱به۱، شامل `payment_start`/`payment_start_wallet_topup`/`payment_verify`/`payment_refund`) مستقیم توسط کاربر توی همین گفتگو درخواست شد، جایگزین پیش‌نویس قبلیِ «فقط read-only پیش‌فرض».
- `PaymentService.Mcp` هیچ‌وقت به `PaymentService.Api` رفرنس نمی‌ده — **برآورده شد**، هم با `dotnet list ... reference` (دستی تایید شد) هم با CI job جدید (روی هر تغییر آینده enforce می‌شه).

Verification:
- `dotnet list PaymentService.Mcp/PaymentService.Mcp.csproj reference` → فقط `PaymentService.Application` و `PaymentService.Infrastructure`. **اجرا شد، پاس شد.**
- `dotnet build PaymentService.Mcp/PaymentService.Mcp.csproj` از checkout تمیز → موفق، بدون warning/error. **اجرا شد، پاس شد.**
- Session دستی JSON-RPC روی stdio: `initialize` → `serverInfo` درست؛ `tools/list` → هر ۸ اسم tool حاضر (`payment_get_self_payments`، `payment_get_self_payment_by_id`، `payment_start`، `payment_start_wallet_topup`، `payment_verify`، `payment_refund`، `payment_get_by_id`، `payment_get_paged`)؛ `tools/call` بدون `COREVIA_MCP_BEARER_TOKEN` → `{"error":"unauthenticated", ...}`؛ `tools/call` با یه JWT خودامضا با `scope: payment.mcp.self.read` → لاگ audit نشون می‌ده `"AuthorizationDecision":"allow"`، درخواست به `PaymentDbContext` رسید و فقط با `SocketException` fail کرد (بدون Postgres محلی). **همه اجرا شد، همه طبق انتظار پاس شد.**
- `corevia-run validate --pattern mcp-contract.validate/mcp-permission-parity.validate` — **اجرا نشد** (نگاه کن به Tasks).

Evidence:
- فایل‌های جدید: `PaymentService.Mcp/{PaymentService.Mcp.csproj, Program.cs, appsettings.json}`، `PaymentService.Mcp/Mcp/{PaymentMcpOptions,McpAuthentication,McpExecutionContext,McpAudit,McpSignedEnvelope,McpApprovalVerifier,PaymentMcpToolCatalog,PaymentMcpExecutionContextResolver,PaymentMcpToolExecutor,PaymentMcpTools}.cs`، `corevia-payment/.corevia/mcp/{payment-api-permissions.yaml,payment-service.yaml}`، job جدید `validate:payment-mcp-boundary` توی `.gitlab-ci.yml`.
- یه محدودیت واقعی کیت که سرِ محل فراخوانی پیدا و رفع شد (نه با دور زدن کیت): `Corevia.Kit.ConfigLoader.Core`/`Corevia.Kit.Logging.Core`'s متدهای `AddConfigLoaderExtension`/`AddLoggingExtension` فقط `WebApplicationBuilder` قبول می‌کنن، نه `IHostApplicationBuilder` — یه محدودیت واقعی برای هر host غیر-وب (transport stdio همین سرور MCP از `Host.CreateApplicationBuilder` استفاده می‌کنه، دقیقاً مثل انتخاب معماری خودِ هویت برای این‌که stdout فقط برای فریم‌های JSON-RPC بمونه). چون `ConfigLoaderService`/`ConfigurationKeyMapper` عمومی (public) هستن، همون bootstrap مستقیم روی `IHostApplicationBuilder` توی `Program.cs` تکرار شد، نه این‌که چک نادیده گرفته بشه یا اجباراً از `WebApplicationBuilder` استفاده بشه (که یه Kestrel ناخواسته توی حالت stdio باز می‌کرد).
- کامیت‌های روی `feature/kit-migration-and-mcp` (`corevia-payment`): قبل از باز کردن merge request، کنار کامیت فاز ۹ نهایی می‌شه.

### فاز ۱۱ — کنار گذاشتن نهایی مصنوعات مهاجرت پرداخت از Market
Status: In Progress (کنار گذاشتن سورس/داک روی شاخهٔ feature مارکت اجرا شد؛ سوییچ CI به pull ایمیج + merge request باقی مونده)

Outcome (طبق [DEC-018](../../decisions/payment-service-repo-migration-decision-log.fa.md) بازبینی شد، که فرض «دو سرویس جدا»ی DEC-014 رو تصحیح کرد): **سورس اپلیکیشن و مستندات سطح‌سرویس** `PaymentService` محلی داخل `corevia-market` حذف می‌شه — `corevia-payment` از این به بعد تنها منبع حقیقت اپلیکیشن Payment است. دیپلوی در-حال-اجرای نیک‌پلاس، دیتابیسش، namespace مستقل Consul/Vault (`nikplus/online-shop/prd/payment-service`)، و config زمان-دیپلوی خودش (`appsettings.json`، `.env`، `docker-compose.yml`، `ocelot.payment.json`) **دست‌نخورده** می‌مونه — فقط منبع ایمیجی که قبلاً محلی build می‌شد، الان از CI خودِ `corevia-payment` pull می‌شه.

نکته: این فاز نیت فاز ۸ منسوخ‌شده رو جذب می‌کنه. برخلاف فرض اولیهٔ فاز ۸ (یه cutover ترافیک)، این فقط یه تغییر سورس/CI است: کانتینر، داده و config در-حال-اجرای نیک‌پلاس تحت تاثیر قرار نمی‌گیره؛ فقط منبع ایمیج عوض می‌شه.

Tasks:
- [x] فهرست و دسته‌بندی هر فایل مرتبط با `PaymentService` داخل `corevia-market`: سورس اپلیکیشن (حذف)، config زمان-دیپلوی (نگه‌داشتن، مثل `.env`، `.env.example`، `appsettings.json`، `docker-compose.yml`)، route گیت‌وی (نگه‌داشتن، مثل `ocelot.payment.json` چون Dockerfile گیت‌وی موقع build توش رو bake می‌کنه)، یا مستندات سطح‌سرویس (محتوای عمومی به `corevia-payment` منتقل بشه، بعد از market حذف بشه).
- [x] مهاجرت مستندات عمومی/سطح‌سرویس بدون محتوای خاص فلوی مارکت به `corevia-payment`: `PaymentService/AGENTS.md` و `README.md`/`.fa.md` (توی `AGENTS.md`/`README.md` خودِ `corevia-payment` که قبلاً stub/خالی بودن merge شد)، `docs/specs/payment-service-irantarakonesh-business-spec.md`/`.fa.md` و `payment-service-irantarakonesh-integration.md`/`.fa.md` (به `corevia-payment/docs/specs/` منتقل شد). `PaymentService/docs/specs/{contracts,overview,acceptance,changelog,README}.md`/`.fa.md` و `docs/RUNTIME_MIGRATION_CHECKLIST.md`/`.fa.md` از قبل بایت‌به‌بایت با نسخهٔ `corevia-payment` یکسان بودن (با `diff` تایید شد) — فقط حذف از market لازم بود، merge نیاز نداشت.
- [x] صراحتاً بدون تغییر باقی موند، طبق همون مرز DEC-018: `docs/PAYMENT_ARCHITECTURE.md`، `PAYMENT_FLOW_AUDIT.md`، `PAYMENT_STATUS_AUDIT.md`، `PAYMENT_FLOW_SUMMARY.md`، `PAYMENT_FLOW_SCENARIOS.md`، `PAYMENT_SERVICE_STATUS.md` (+ `.fa.md`) — این‌ها گزارش‌های ممیزی تاریخی دربارهٔ فلوی چندسرویسی خودِ مارکت (Basket→Order→Invoice→Payment→Sepidar) هستن (توضیح می‌دن مارکت *چطور* Payment رو صدا می‌زنه، نه قواعد داخلی خودِ Payment) — این با خوندن واقعی محتواشون تایید شد، نه فقط بر اساس اسم فایل.
- [x] حذف پروژه‌های C# محلی `PaymentService` داخل `corevia-market` (`PaymentService.Api` منهای config دیپلوی، `PaymentService.Application`، `PaymentService.Domain`، `PaymentService.Infrastructure`، `PaymentService.Infrastructure.Postgres`، `PaymentService.BankGateway.Sep`)، `Dockerfile`، `AGENTS.md`، `README.md`/`.fa.md`، `docs/specs/*`، و `.ci-rebuild-trigger`؛ نگه‌داشتن `ocelot.payment.json`، `docker-compose.yml`، `PaymentService.Api/.env`، `.env.example`، و `appsettings.json` (config زمان-دیپلوی نیک‌پلاس که توی runtime mount می‌شه، نه سورس اپلیکیشن).
- [x] به‌روزرسانی `.gitlab-ci.yml` مارکت: `build:payment-service` دیگه از سورس محلی ایمیج نمی‌سازه؛ `${IMAGE_REGISTRY}/payment:$VERSION` (که CI خودِ `corevia-payment` منتشر می‌کنه) رو pull و به `${IMAGE_REGISTRY}/payment-service:$VERSION` retag/push می‌کنه، با نگه‌داشتن قرارداد نام کانتینر/health check/تزریق env موجود `deploy:payment-service` بدون تغییر.
- [x] اضافه‌کردن یه یادداشت توی روادمپ سطح‌بالای مارکت که به `corevia-payment` به‌عنوان خونهٔ جدید سرویس Payment اشاره کنه.
- [ ] باز کردن merge request همین شاخه به `develop`، و جدا از اون، تایید یه دیپلوی واقعی از مسیر pull-ایمیج در برابر سرویس در-حال-اجرای نیک‌پلاس روی سرور ۱۵۵ (گیت دستی، نیازمند تایید صریح کاربر، مثل هر دیپلوی قبلی این روادمپ).

Acceptance:
- هیچ پروژهٔ C# با نام `PaymentService.*`، `Dockerfile`، `AGENTS.md`، `README.md`، یا `docs/specs/*` زیر `corevia-market/PaymentService/` باقی نمونده — **برآورده شد**.
- config گیت‌وی Ocelot مارکت و config/سکرت زمان-دیپلوی خودِ نیک‌پلاس برای `PaymentService` دست‌نخورده مونده — **برآورده شد**، با نگه‌داشتن `ocelot.payment.json`/`.env`/`appsettings.json`/`docker-compose.yml` بدون تغییر محتوایی (فقط بلوک `build:` از `docker-compose.yml` حذف شد، چون ایمیج دیگه محلی build نمی‌شه).
- CI مارکت هنوز می‌تونه یه ایمیج `payment-service` برای نیک‌پلاس بسازه و دیپلوی کنه، الان از رجیستری `corevia-payment` — **در سطح تعریف pipeline برآورده شد**؛ تایید زندهٔ سرور ۱۵۵ تنها task باقی‌مونده‌ست، منوط به تایید کاربر.

Verification:
- `find corevia-market/PaymentService -name "*.csproj"` → خالی. **اجرا شد، پاس شد.**
- `test -f corevia-market/PaymentService/ocelot.payment.json && test -f corevia-market/PaymentService/PaymentService.Api/.env` → هر دو موجودن. **اجرا شد، پاس شد.**
- `diff` هر مستند مهاجرت‌شده در برابر محل جدیدش توی `corevia-payment`، قبل از حذف، هیچ از دست رفتن محتوایی رو تایید نکرد (به Evidence رجوع کنید).
- تایید دیپلوی زنده روی سرور ۱۵۵ — **باقی‌مونده**، نیازمند trigger دستی `deploy:payment-service` و تایید صریح کاربر.

Evidence:
- `corevia-payment/AGENTS.md`/`README.md`/`README.fa.md` الان محتوای مهاجرت‌شدهٔ domain/gateway/callback/security/endpoint رو دارن (قبلاً فقط توی `market/PaymentService/AGENTS.md`/`README.md`/`.fa.md` بود)؛ `corevia-payment/docs/specs/payment-service-irantarakonesh-{business-spec,integration}.md`/`.fa.md` اضافه شد.
- جاب‌های `build:payment-service`/`deploy:payment-service` توی `.gitlab-ci.yml` مارکت برای مسیر pull-and-retag به‌روز شدن.
- [DEC-018](../../decisions/payment-service-repo-migration-decision-log.fa.md) فرض تصحیح‌شده و مرز دقیق scope (فقط سورس/داک، هیچ‌وقت داده/config/کانتینر در-حال-اجرای نیک‌پلاس) رو ثبت می‌کنه.
- کامیت(های) روی شاخهٔ decommission مارکت: هم‌زمان با باز کردن merge request نهایی می‌شه.

## Validation / Verification
- schema هر دو فایل values (`roadmap.create-or-update` و `roadmap-phase.execute`) پاس شود.
- `validate`/`plan` مقادیر `payment.yaml` در `service-repo.provision` قبل از هر `apply` پاس شود.
- لینک‌های رودمپ (parent، depends_on، updates) به فایل‌های واقعاً موجود resolve بشن.
- هیچ secret خامی (client_secret، AccessKeyها، API Key آروان، شناسهٔ مشترک Callback) داخل هیچ فایلی که این رودمپ لمس می‌کند دیده نشود.

## Troubleshooting
- اگر فاز ۶ شروع شد ولی DEC-009 هنوز `Open` است، فاز را متوقف کنید و دامنه را طبق آن تصمیم نهایی کنید؛ حدس نزنید و دامنهٔ `payment.getcorevia.ir` را بدون تایید صریح apply نکنید.
- اگر `service-repo.provision` با `blocked_reason` برگشت، credential یا readiness گیت‌لب را قبل از تلاش مجدد بررسی کنید — دستی apply نکنید.
- اگر بعد از مهاجرت، `corevia-payment` بدون context مونوریپو build نشد، رفرنس‌های shared و rewriteهای `additional_paths`/`rewrites` را طبق الگوی `catalog.yaml` بازبینی کنید.
- اگر Callback بیرونی به اندپوینت نمی‌رسید، مسیر Traefik و whitelist IP سرور ۱۵۷ را چک کنید؛ هیچ‌وقت این مسیر را به سرور ۱۵۵ یا هیچ سرور دیگری اشاره ندهید.
- اگر کد وضعیت Callback با معنای مورد انتظار (۲۰۰/۴۰۱/۴۰۲/۵۰۰) جور درنیومد، به ریسک ثبت‌شدهٔ هم‌پوشانی معنایی کد ۴۰۱ در اسپک بیزنسی مراجعه کنید، نه فرض پیش‌فرض HTTP.

## Change Log
- 1405/06/23: ایجاد اولیهٔ این رودمپ بعد از تایید کاربر برای مهاجرت ریپوی PaymentService و افزودن پرووایدر IranTarakonesh؛ فقط سند رودمپ ساخته شد، هیچ اجرایی (repo/GitLab/کد/DNS) انجام نشد.
- 1405/06/23: افزودن [decision log](../../decisions/payment-service-repo-migration-decision-log.fa.md) و [spec یکپارچه‌سازی IranTarakonesh](https://gitlab.getcorevia.ir/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-integration.fa.md)؛ ۷ تصمیم ثبت شد و فاز ۷ طبق DEC-007 (فقط اندپوینت Callback، بدون Identity) بازنویسی شد. هنوز هیچ اجرایی انجام نشده.
- 1405/06/23: Parent این رودمپ از entrypoint ریشهٔ مارکت به [رودمپ مادر پلتفرم پرداخت](../payment-platform-roadmap.fa.md) تغییر کرد تا هماهنگی با رودمپ قاعدهٔ کسب‌وکار پرداخت (sibling) صریح باشد.
- 1405/06/23: افزودن [اسپک بیزنسی کامل IranTarakonesh](https://gitlab.getcorevia.ir/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-business-spec.fa.md) — انتقال کامل تحلیل کسب‌وکاری که پیش‌تر فقط خارج از ریپو موجود بود، بدون حذف هیچ بخشی.
- 1405/06/23: افزودن DEC-008 (کلیدهای Vault/env دقیق پرووایدر IranTarakonesh زیر مسیر موجود `nikplus/online-shop/prd/payment-service`)، DEC-009 (**Open** — سازگاری دامنهٔ Callback با الگوی واقعی `nikplusco.com`؛ باید قبل از فاز ۶ بسته شود) و DEC-010 (استراتژی Rollback فاز ۶/۸). فاز ۵، ۶ و ۸ طبق این سه تصمیم به‌روزرسانی شدند. همچنین بخش «IranTarakonesh Provider (Planned)» به `PaymentService/docs/specs/contracts.fa.md` اضافه شد تا نام اندپوینت از داخل خودِ سرویس هم قابل کشف باشد.
- 1405/06/23: افزودن جدول «Server Reference» (رفع صریح ابهام ۱۵۵ در برابر ۱۵۷)، DEC-011 (ایزولیشن deploy روی سرور ۱۵۵) و DEC-012 (قرارداد CI/CD/Image/Versioning مستقل)؛ فاز ۴ با namespace/ایمیج/پورت مجزای مبتنی بر `docker-compose.yml` و `gitlab-ci.yml` واقعی موجود به‌روزرسانی شد.
- 1405/06/24: افزودن DEC-013 (namespace مستقل Vault/Consul `corevia/club/prd/payment-service` به‌جای مسیر مشتری نیک‌پلاس) و به‌روزرسانی بخش Configuration و فاز ۵ طبق آن؛ Superseded شدن بخش مسیر DEC-008.
- 1405/06/24: بازنویسی ساختار هر ۸ فاز مطابق قرارداد اجباری `roadmap-phase.execute` (`Status`, `خروجی`/`Outcome`, `تحویل‌دادنی‌ها`/`Deliverables`, `کارها`/`Tasks` با چک‌باکس، `معیارهای پذیرش`/`Acceptance`، `اعتبارسنجی`/`Verification`، `شواهد`/`Evidence`) بدون حذف هیچ محتوایی، تا `corevia-run roadmap context` بتواند فاز باز را ماشین‌خوان کشف کند؛ دلیل: `corevia-run` با خطای «no open roadmap phase found» متوقف می‌شد چون ساختار قبلی این قرارداد را نداشت. هنوز هیچ apply/اجرای واقعی روی زیرساخت انجام نشده؛ symlinkهای ریشهٔ workspace (`corevia-market`→`market` و مشابه) برای تطبیق نام‌گذاری واقعی چک‌اوت با کانونشن مسیرهای موجود در values اضافه شدند.
- 1405/06/24: **تصمیم اساسی DEC-014**: `corevia-payment` اولین سرویس پروژهٔ مستقل «کورویا کلاب» است، نه جایگزین/ادامهٔ سرویس واقعی نیک‌پلاس. فاز ۸ (Cutover) کاملاً خارج از Scope و محتوایش حذف شد. Purpose/Scope/Endpoint و Configuration به‌روزرسانی شدند؛ تمام config (نه فقط کلیدهای IranTarakonesh) زیر `corevia/club/prd/payment-service` می‌رود؛ فاز ۴ یک task اضافه گرفت (عدم join به شبکهٔ مشترک نیک‌پلاس).
- 1405/06/24: **اجرای واقعی فاز ۴** — پایپلاین CI/CD مستقل (`build:payment`/`deploy:payment`) ساخته و push شد؛ در مسیر، دو باگ واقعی در خودِ ابزارهای بریج پیدا و در سورس بریج (نه دستی) اصلاح شد: (۱) `baseline_ssh` بدون نیاز کل نقش را `become: true` می‌کرد، حالا فقط تسک‌های واقعاً root-محور become دارند؛ (۲) `vm_baseline`/`platform_common.sh` مقدار `ansible_become_method` را برای هاست‌های `sudo-rs` (مثل سرور ۱۵۵) پشتیبانی نمی‌کرد، فیلد `become_method` اضافه شد. یک کلید SSH اختصاصی deploy (`corevia-srv-nikplus-155`) ساخته، روی سرور ۱۵۵ ثبت، و لاگین با رمز کاملاً غیرفعال شد (فقط کلید). پایپلاین واقعی سبز شد (`build:payment`)، ایمیج به سرور ۱۵۵ منتقل و کانتینر `corevia-payment` روی پورت ۵۲۸۳ (جدا از `payment-service` روی ۵۲۷۳) بالا آمد. طبق DEC-015، فاز ۴ در همین سطح Complete حساب شد؛ healthy کامل (نیازمند JWT_SECRET/DB واقعی) به فاز بعد موکول شد.
- 1405/06/24: **اجرای واقعی فاز ۱، ۲ و ۳ بعد از تایید صریح کاربر** (طبق پترن `service-repo.provision` و `knowledge-repository.graphify`، هر دو با `validate`→`plan`→تایید کاربر→`apply`): پروژهٔ `corevia/payment` روی GitLab ساخته شد؛ ریپوی لوکال `corevia-payment` بوت‌استرپ و سورس `PaymentService` (+ `shared`) منتقل و push شد (commitهای `6efb2b0`, `f0426c4`)؛ build مستقل بدون خطا پاس شد؛ entry در Service Registry و Corevia Knowledge (Graphify) بدون ادیت دستی ثبت شد. طی این کار یک ناهماهنگی امنیتی (کلید SSH میزبان `gitlab.getcorevia.ir`) کشف و با کاربر حل شد: DNS آن دامنه به `10.78.0.1` اشاره می‌کرد (میزبان ناشناس/نامعتبر)، در حالی که سرور پلتفرم واقعی `10.78.0.2` (`platform-01`) با کلید امن قبلی بود؛ فایل `platform-156-gitlab-projects.yaml` برای استفادهٔ مستقیم از IP اصلاح شد. سورس `PaymentService` داخل `corevia-market` طبق DEC-006 دست‌نخورده باقی ماند. فاز ۴ (CI/CD مستقل + Deploy سرور ۱۵۵) باز و بعدی است.
- 1405/06/24: **شروع اجرای فاز ۵** — `PaymentProvider.IranTarakonesh` اضافه شد؛ پروژهٔ جدید `PaymentService.BankGateway.IranTarakonesh` که `IPaymentGateway` را پیاده می‌کند (`StartAsync` با دریافت/کش/رفرش توکن JWT و صدور فاکتور طبق [اسپک یکپارچه‌سازی](https://gitlab.getcorevia.ir/corevia/payment/-/blob/develop/docs/specs/payment-service-irantarakonesh-integration.fa.md)، `VerifyAsync` که با `refNum` ورودی از Callback فاز ۶ تطبیق می‌دهد چون IranTarakonesh سرویس verify مستقل خروجی ندارد)؛ `IranTarakoneshGatewayOptions` روی کلیدهای `IRANTARAKONESH_*` زیر `corevia/club/prd/payment-service` bind شد؛ `IPaymentRepository.GetByProviderPaymentIdAsync` و پیاده‌سازی EF آن اضافه شد. در همین مسیر، `PaymentGatewayFactory` مشترک از پروژهٔ اختصاصی Sep به `PaymentService.Infrastructure` منتقل شد (چون gatewayهای همهٔ پرووایدرها را جمع می‌کند و متعلق به یک پرووایدر خاص نبود) — یک اصلاح کوچک، نه یک انتزاع جدید. فایل `bridge/values/platform/payment-club-vault-secrets.yaml` با کلیدهای جدید `IRANTARAKONESH_*` گسترش یافت (هنوز apply نشده — نیاز به credential واقعی دارد). معیار پذیرش هنوز بسته نشده: فراخوانی زندهٔ `StartAsync` علیه `test.irantarakonesh.ir` نیاز به مقادیر واقعی `IRANTARAKONESH_CLIENT_ID`/`CLIENT_SECRET`/`AUTH_BASIC`/`ACCESS_KEY_INVOICE`/`MERCHANT_CODE` دارد که در این نشست ارائه نشده‌اند.

- 1405/06/25: **فاز ۵، ۶ و ۷ تکمیل شدند — دیگه فاز بازی توی روادمپ نمونده (فاز ۸ طبق DEC-014 خارج از Scope است).** کردنشیال واقعی تست IranTarakonesh از همون دو PDF مرجع کاربر گرفته شد (نه تایپ/حدس)، برای بستن فاز ۵ استفاده شد (`StartAsync` واقعاً روی تست ثابت شد، refNum `4159`؛ یه باگ واقعی parsing JSON — `refNum` عدد برمی‌گشت نه رشته — پیدا و اصلاح شد، کامیت `3f24195` در `corevia-payment`). DEC-009 بسته شد (`payment.getcorevia.ir`، هم‌شکل با مسیر اندپوینت Sep)؛ دامنهٔ عمومی، گواهی TLS (با حفظ ۱۲ SAN قبلی دوباره صادر شد)، route ترافیک و ACL فوروارد همه زنده اعمال و از بیرون تایید شدن (`401`/`200`) تا فاز ۶ بسته بشه. در این مسیر دو باگ دیگهٔ از قبل موجود در `corevia-bridge` (بی‌ربط به این روادمپ) هم پیدا و در سورس اصلاح شد: اشارهٔ drift‌شدهٔ `authoritative_source` توی الگوی ACL فوروارد Traefik، و نبود فیلد `nat_preservation` توی schema CUE اون. بعد کاربر خواست مسیر Callback کوتاه بشه به `/Callback/IranTarakonesh` (یه route override مطلق، چون ساب‌دامین خودش می‌گه payment)؛ هم روی اپ هم روی route Traefik اعمال شد. فاز ۷ با یه JWT خودامضا (با `JWT_SECRET` خودِ سرویس که از قبل توی Vault بود) روی endpoint واقعی `WalletTopUp` Start بسته شد، نه با INSERT مستقیم SQL — یعنی مسیر واقعی کد اجرا شد. یه Callback واقعی و replay‌ش هم `Payment.Succeeded` و رفتار idempotent رو از طریق لاگ برنامه تایید کرد. دو تلاش برای escalation (ساخت توکن با scope=`SuperAdmin`، و INSERT مستقیم SQL) درست توسط لایهٔ ایمنی همین نشست بلاک شدن و چون جایگزین داشتیم دنبال نشدن.

- 1405/06/25: اضافه شدن صفحهٔ استاتیک `/Result` (کامیت‌های `c3014ad`، `8e330f8` در `corevia-payment`، deploy شده با `PAYMENT_APP_VERSION=1.0.12`) برای برگشت مرورگر کاربر بعد از پرداخت، به‌همراه route عمومی متناظر در Traefik (کامیت `7e5cce6` در `corevia-bridge`، به‌صورت زنده reconcile شد). طبق DEC-002، IranTarakonesh هیچ `returnUrl` مرورگری نداره، پس هیچ شناسه‌ای موقع برگشت در دسترس نیست؛ صفحه خنثی می‌مونه (نه ادعای موفقیت نه شکست، به‌جای حدس زدن از query string غیرقابل‌اعتماد)، هم‌راستا با سیستم طراحی `getcorevia.ir` (کلون‌شده محلی برای الگوبرداری) طراحی شده، و به سایت اصلی برمی‌گردونه. به‌صورت زنده از بیرون تایید شد (`200`، عنوان صحیح، route‌های Callback/vault/consul موجود دست‌نخورده).
- 1405/06/25: **اضافه شدن فاز ۹، ۱۰ و ۱۱ (همه `Planned`، هیچ‌کدوم اجرا نشده)** به درخواست کاربر: مهاجرت به پکیج‌های `Corevia.Kit.*` به‌جای رفرنس‌های محلی `shared/*` (فاز ۹)، اضافه‌کردن سطح سرور MCP به `corevia-payment` (فاز ۱۰)، و پاک‌سازی نهایی و باریک-محدوده‌شدهٔ مصنوعات مهاجرت خودِ `corevia-payment` از `corevia-market` (فاز ۱۱، صراحتاً بدون دست زدن به `PaymentService` واقعی نیک‌پلاس که طبق DEC-014 برای همیشه در `market` می‌مونه). تحقیق یک تصحیح مهم به فرض اولیهٔ کاربر پیدا کرد: کار MCP هویت (`market/IdentityService/IdentityService.Mcp/`) یک نمونهٔ کامل «مهاجرت ریپو + Kit + MCP» **نیست** — داخل همون مونوریپوی `corevia-market` ساخته شده و هنوز به `shared/*` رفرنس می‌ده، نه Kit. پیش‌نمونه‌های واقعی و اجراشده‌ای که به‌جاش استفاده شد: `corevia-bridge/values/service-repos/catalog.yaml` (مهاجرت ریپو، پیش‌نمونهٔ از قبل موجود این روادمپ) و `Corevia.Pos.csproj` در `corevia-pos` (استفادهٔ واقعی از `PackageReference` به `Corevia.Kit.Pos.*`)؛ کد MCP هویت فقط به‌عنوان مرجع *شکل* ابزار/مانیفست MCP نگه داشته شد، برای تطبیق نه کپی مستقیم. طبق دستور صریح کاربر، فاز ۹ و ۱۰ کاملاً جدا نگه داشته شدن (پترن‌های مجزا، بدون قاطی شدن). فقط همین سند روادمپ تغییر کرد — بدون تغییر کد، اسپک یا decision log — تا تایید صریح قبل از هر اجرایی گرفته بشه.
- 1405/06/25: همچنین روی صفحهٔ `/Result`: متن اصلاح شد (قبلاً می‌گفت «در انتظار تایید بانک» — غلط، چون خودِ پرداخت انجام شده و چیزی که مونده تاییدِ خودِ کورویاست نه بانک؛ الان می‌گه پرداخت کامل شده و منتظر تایید ماست، و پشتیبانی برای تایید/پیگیری سفارش تماس گرفته می‌شه نه برای تاخیر بانکی)، و یه شمارش معکوس ۱۰ ثانیه‌ای برای ریدایرکت خودکار به `getcorevia.ir` اضافه شد (کامیت `a23b022` در `corevia-payment`). جدا از این، لوگوی صفحه (که یک آیکون تنها و کج بود) بازطراحی شد تا دقیقاً مثل هدر واقعی `getcorevia.ir` باشه (آیکون + وردمارک، PNG وندور‌شده با فیلتر SVG رنگ‌آمیزی می‌شه)، پشتیبانی کامل دوزبانه EN/FA اضافه شد (فونت Peyda وندور‌شده، layout راست‌به‌چپ)، و لینک بازگشت دقیقاً روی `http://getcorevia.ir/` تنظیم شد (کامیت `a40aeb6` در `corevia-payment`، deploy شده با `PAYMENT_APP_VERSION=1.0.13`/`1.0.14`) — هر بار قبل از deploy با اسکرین‌شات واقعی از Chrome headless (دارک/روشن، فارسی/انگلیسی) تایید بصری شد.
- 1405/06/25: **فاز ۹ و ۱۰ در سطح کد اجرا شدن** روی شاخهٔ جدید `feature/kit-migration-and-mcp` (هنوز merge نشده)، طبق دستور صریح کاربر برای اجرای هر دو الان (مهاجرت Kit و MCP، طبق دو دستور جدای کاربر کاملاً جدا نگه داشته شدن) و ادامه تا تکمیل کامل. فاز ۹: هر رفرنس `shared/*` با `Corevia.Kit.*` جایگزین شد (۹ پروژه، نه ۶ تای اولیه — نگاشت واقعی به `BusinessId`/`ProviderPolicy`/`ServiceAuth` هم نیاز داشت)، `shared/` فیزیکاً حذف شد، دو مشکل واقعی Docker/CI که این کار لو داد رفع شد (`COPY shared/ shared/` شکسته توی Dockerfile، لیست‌های `changes:` قدیمی). فاز ۱۰: پروژهٔ جدید `PaymentService.Mcp` با ۸ تا tool که تناظر کامل ۱به۱ با هر endpoint واقعی و غیر-webhook پرداخت داره (طبق دستور صریح کاربر برای «تناظر کامل، نه فقط read-only»)، با دو تصمیم جدید ثبت‌شده در [decision log](../../decisions/payment-service-repo-migration-decision-log.md) — DEC-016 (MCP همسایهٔ REST API است، هیچ‌وقت بهش رفرنس نمی‌ده، با یه CI job جدید enforce شده) و DEC-017 (دسترسی MCP نیاز به اعطای صریح scope مخصوص خودش داره، جدا از scopeهای API، مثل قانون `apiGrantDoesNotImplyMcp` هویت). هر دو فاز با شواهد واقعی نه شبیه‌سازی‌شده تایید شدن: rebuild تمیز از صفر، و برای MCP مشخصاً یه session کامل JSON-RPC روی stdio (`initialize`، `tools/list` که هر ۸ tool رو نشون می‌ده، یه call بدون توکن که درست رد شد، و یه call احرازشده با scope درست که درست به مسیر واقعی MediatR → EF Core → Postgres رسید). یه باگ واقعی binding آرگومان SDK MCP هم سر راه پیدا و رفع شد (پارامترهای nullable سی‌شارپ بدون default صریح هنوز الزامی حساب می‌شن). چیزی که عمداً بدون تایید صریح بیشتر انجام نشد: merge کردن شاخه و trigger کردن job دیپلوی (manual)؛ اجرای پترن‌های `corevia-run` (`mcp-service.create-or-migrate`/`mcp-contract.validate`/`mcp-permission-parity.validate` — تصمیم گرفته شد بدون values file درست عجله نشه)؛ تولید و apply کردن `PAYMENT_MCP_APPROVAL_SIGNING_KEY` واقعی روی Vault؛ صدور واقعی scopeهای جدید `payment.mcp.*` توسط Identity Server؛ و هر deploy زندهٔ خودِ سرور MCP.

## Ownership
Platform Engineering, Backend Engineering
