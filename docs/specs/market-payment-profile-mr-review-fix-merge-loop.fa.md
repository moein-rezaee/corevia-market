[English](./market-payment-profile-mr-review-fix-merge-loop.md) | [Roadmap](../roadmaps/services/market-payment-profile-delivery-roadmap.fa.md)

# گزارش فاز ۵ - چرخه Review، Fix و Merge MR پرداخت/پروفایل

## Scope
این گزارش evidence اجرای کنترل‌شده Phase 5 در تاریخ 2026-06-18 و تکمیل feedbackهای runtime در تاریخ 2026-06-19 است. هدف فاز، triage feedbackهای MR بک‌اند/فرانت، اصلاح‌های لازم، validation تازه و آماده‌سازی merge بود. commit/push و MR creation با approval جدا انجام شد. merge، deploy، publish یا mutation روی Nexus انجام نشد. mutation محدود Consul برای keyهای غیرحساس Order wallet top-up با approval کاربر انجام و readback شد.

## اصلاح فعلی CI (2026-08-28)
- MR فعال مارکت `!163` مربوط به تحویل Identity/MCP است. pipeline `2640` قبل از اجرای scriptها fail شد، چون image runner به مسیر بازنشسته `192.0.2.2:8082` اشاره می‌کرد و endpoint connection refused می‌داد.
- اصلاح انجام‌شده imageهای job/service در CI، defaultهای Docker، fallbackهای Compose، source NuGet، helperها و restore Docker را به مسیرهای canonical Corevia Bridge منتقل می‌کند: Docker روی `nexus.example.invalid:8083` و NuGet روی `nexus.example.invalid:8081`.
- credential ذخیره‌شده Nexus از source حذف شد. jobهای build config احراز‌شده NuGet را از متغیرهای runtime می‌سازند و فقط به‌صورت secret BuildKit به Docker می‌دهند.
- pipeline جایگزین باید از origin خود runner readback شود تا بلاکر CI بسته اعلام شود. این یادداشت مجوز merge یا deploy نیست.

## Branch State
- Backend: `corevia-market`, branch `feature/market-payment-profile-roadmap`, upstream `origin/feature/market-payment-profile-roadmap`, worktree قبل از ثبت evidence clean بود.
- Frontend: `corevia-nikplus-ui`, branch `feature/nikplus-market-payment-profile-ui-roadmap`, upstream `origin/feature/nikplus-market-payment-profile-ui-roadmap`.

## MR Readback
- GitLab remoteها:
  - backend: `http://gitlab.example.invalid/corevia/market.git`
  - frontend: `http://gitlab.example.invalid/corevia/nikplus-ui.git`
- بعد از فعال شدن VPN، login session موقت و read-only به GitLab API موفق شد و پروژه‌ها readback شدند:
  - backend project: `corevia/market`
  - frontend project: `corevia/nikplus-ui`
- ابتدا query مربوط به MRهای باز برای هر دو branch نتیجه `NO_OPEN_MR` داد.
- با approval جدا، commit/push انجام و MRها ساخته شدند:
  - backend MR: `http://gitlab.example.invalid/corevia/market/-/merge_requests/46`
  - frontend MR: `http://gitlab.example.invalid/corevia/nikplus-ui/-/merge_requests/2`
- readback بعد از ساخت MR:
  - backend: `opened`, `mergeable`, no conflicts, blocking discussions resolved, pipeline `pending` (`http://gitlab.example.invalid/corevia/market/-/pipelines/646`)
  - frontend: `opened`, `mergeable`, no conflicts, blocking discussions resolved, pipeline `pending` (`http://gitlab.example.invalid/corevia/nikplus-ui/-/pipelines/647`)
- readback بعد از push اصلاح runtime:
  - backend: `opened`, `checking`, no conflicts, blocking discussions resolved, head pipeline `pending` (`http://gitlab.example.invalid/corevia/market/-/pipelines/649`)
  - frontend: `opened`, `mergeable`, no conflicts, blocking discussions resolved, head pipeline `pending` (`http://gitlab.example.invalid/corevia/nikplus-ui/-/pipelines/647`)
  - pipelineهای قبلی backend MR بعد از push جدید cancel شدند.
- user notes/reviewer feedback: none found at readback time.
- `glab` در محیط فعلی در دسترس نبود.
- نتیجه: فاز ۵ تا پاس شدن CI/MR checks و تصمیم روی `SEC-CRED-001` باز می‌ماند. merge همچنان approval جدا لازم دارد.

## Local Fix Loop
- lint هدفمند فرانت ابتدا روی فایل‌های checkout/result/top-up/signup/profile/proxy fail شد.
- `eslint --fix` فقط روی فایل‌های feature فرانت اجرا شد.
- اصلاح دستی محدود:
  - حذف `async` بدون `await` از helper داخلی `fetchProfile`.
  - حذف importها، destructureها و computedهای unused در `pages/profile/index.vue`.
  - ثبت disable محدود برای rule قدیمی `vue/no-multiple-template-root` روی صفحه profile که برای Vue 3/Nuxt 3 با `Teleport` معتبر است.
- scope تغییرات فرانت: فایل‌های feature checkout/result/profile/customer routing و componentهای payment/delivery/result.

## Validation
- Backend:
  - pipeline شماره `702` روی develop دسترسی موفق به منبع خصوصی NuGet را ثابت کرد و سپس دو ایراد مستقل زیرساختی را آشکار کرد: bind فقط‌خواندنی config داکر Runner مانع جایگزینی اتمیک credential می‌شد و proxy سازگاری IP، body مربوط به uploadهای chunked Docker را forward نمی‌کرد. اصلاح proxy با upload واقعی chunked به اندازه ۱ MiB تأیید شد (`POST=202` و `PATCH=202`) و CI اکنون از مسیر config محلی هر job استفاده می‌کند.
  - در pipeline شماره `704` دانلود packageهای OTP کامل شد، اما restore هنگام بررسی revocation packageهای signed متوقف ماند. trace پردازش، انتظار تکراری DNS برای hostهای خارجی CRL/OCSP متعلق به Symantec را بدون اتصال فعال به Nexus نشان داد؛ CI اکنون در runner ایزوله revocation mode آفلاین NuGet را با حفظ اعتبارسنجی signature انتخاب می‌کند.
  - pipeline شماره `706` نشان داد variable سطح job مربوط به revocation وارد build stage داکر نشده بود؛ OTP، Notification و Gateway در restore timeout شدند. این mode اکنون صریحاً در build stage همه Dockerfileهای سرویس تنظیم شده و build واقعی OTP بدون cache روی میزبان Runner، graph مربوط به API را در ۶٫۴۹ ثانیه restore کرد. همین pipeline ثابت کرد layerها و manifest سپیدار قبلاً موفق منتشر شده بودند و retry مربوط به tag immutable نسخه `1.0.31` از Nexus پاسخ 400 می‌گرفت؛ pushهای بک‌اند اکنون محتوای موجود یکسان را verify و فقط immutable conflict واقعی را رد می‌کنند.
  - pipeline شماره `712` هر ۱۲ image را موفق build کرد، اما همه deployهای دستی fail شدند؛ Docker 29 روی `srv-nikplus-155` از containerd image store استفاده می‌کرد و با وجود metadata مربوط به insecure registry در Engine، برای registry خصوصی `192.0.2.2:8082` به‌اشتباه HTTPS را اجبار می‌کرد. اکنون گروه operator مجاز Docker به socket مربوط به containerd دسترسی دارد و همه deployها قبل از اجرای Compose با local image، pull احرازشده plain-HTTP را با namespace کامل `corevia` انجام می‌دهند. pull دقیق image نسخه `1.0.32` سپیدار از compose روی میزبان مقصد پاس شد.
  - `dotnet build shared/ConfigLoaderExtension/ConfigLoaderExtension.csproj /p:UseSharedCompilation=false /m:1` passed بدون warning.
  - `dotnet build OrderService/OrderService.Api/OrderService.Api.csproj /p:UseSharedCompilation=false /m:1` passed با 3 warning موجود.
  - `dotnet build PaymentService/PaymentService.Api/PaymentService.Api.csproj /p:UseSharedCompilation=false /m:1` passed با 1 warning موجود.
- Frontend:
  - lint هدفمند پس از fix passed:
    - checkout callback/result
    - profile/signup
    - payment result/top-up proxies
    - customer profile proxies
    - payment/delivery/result components
    - customer composable و routing helper
  - `npm run build` پس از fix passed.
  - warning npm درباره config قدیمی `always-auth` و warning chunk مربوط به import همزمان `Toast.vue` باقی ماندند؛ blocker build نیستند.

## Security Review
- scan محدود نشان داد هنوز referenceهای credential خام در helper scriptها، CI یا docs قدیمی frontend/backend وجود دارد. مقدارها در این گزارش تکرار نمی‌شوند.
- این مورد برای MR delivery یک security blocker/required feedback باقی می‌ماند مگر اینکه owner تصمیم بگیرد از scope این MR خارج شود و remediation جدا ثبت کند.

## Runtime Config/Secret Review
- `ConfigLoaderExtension` دیگر در نبود `CONFIG_CENTER_PREFIX` یا `SECRET_STORE_PATH` به مسیر پیش‌فرض `notification-service` نمی‌رود؛ در این حالت provider مرکزی skip می‌شود و سرویس از appsettings/env fallback استفاده می‌کند.
- نسخه `ConfigLoaderExtension` برای این تغییر contract/runtime به `1.1.2` bump شد و README/specهای دو زبانه آن به‌روز شدند.
- bootstrap envهای `CONSUL_HTTP_ADDR`, `CONSUL_HTTP_TOKEN`, `CONFIG_CENTER_PREFIX`, `VAULT_ADDR`, `VAULT_TOKEN`, `SECRET_STORE_PATH` حذف نشده‌اند و در قرارداد runtime باقی مانده‌اند.
- `ServiceDiscoveryExtension` همچنان discovery-first است و برای base URLها fallbackهای env/appsettings را نگه می‌دارد؛ بنابراین سرویس می‌تواند بدون Consul/Vault هم isolated launch شود.
- برای `OrderService.Api` فایل `.env.example` اضافه شد تا bootstrap providerها، fallback base URLها و keyهای Vault-first مستند باشند.
- metadata نسخه runtime `OrderService.Api` به `1.2.11` bump شد و changelog سرویس ورودی `0.5.9` گرفت.
- Consul readback نهایی:
  - `nikplus/online-shop/prd/payment-service`: `key_count=50`, `missing=none`
  - `nikplus/online-shop/prd/order-service`: `key_count=112`, `missing=none`
- Vault readback نهایی، فقط key inventory:
  - `nikplus/online-shop/prd/payment-service`: `key_count=10`, `missing=none` برای keyهای لازم این فاز
  - `nikplus/online-shop/prd/order-service`: `key_count=7`, `missing=none` برای keyهای لازم این فاز
- هیچ مقدار secret در evidence ثبت نشده است.

## Database Initializer Review
- در `PaymentService.Infrastructure.Postgres/DbInitializer.cs` استفاده از `EnsureCreatedAsync` وجود ندارد. مسیر فعلی اگر database موجود نباشد آن را ایجاد می‌کند و سپس `MigrateAsync` را اجرا می‌کند؛ بنابراین ensure-create database در Payment حذف نشده، بلکه از `EnsureCreated` به مسیر migration-based منتقل شده است.
- مورد مرتبط دیگری که پیدا شد: `BasketService.Infrastructure.Postgres/DbInitializer.cs` هنوز `EnsureCreatedAsync` دارد؛ این تغییر جزو scope MR پرداخت/پروفایل نبود.

## Cache Extension Parity
- Market shared `CacheService` و Corevia Kit Cache هر دو `TrySetAsync<T>` دارند.
- Redis providerها در هر دو مسیر با atomic `SET NX`/TTL پیاده‌سازی شده‌اند و Memory providerها parity محلی/تستی را حفظ کرده‌اند.
- نسخه market `CacheExtension` به `1.1.0` bump شد و README/changelog آن API جدید `TrySetAsync` را ثبت کرد.
- counterpartهای کیت برای Cache هم روی همان branch کیت sync شدند: `Corevia.Kit.Cache.Abstractions`, `Core`, `Providers.Memory`, `Providers.Redis` همگی به `1.1.0` bump شدند و README/changelog دو زبانه به‌روز شد.
- counterpart کیت برای ConfigLoader هم در `corevia-kit` sync شد: branch `feature/kit-configloader-standalone-fallback`، commit `6e58d84`، package `Corevia.Kit.ConfigLoader.Core` نسخه `1.0.1`. push/MR کیت هنوز gate جدا دارد.

## Backend Deploy Health Gate
- در تاریخ 2026-06-23 مشخص شد ۱۲ job دستی deploy موجود هستند، اما پس از rollout هیچ health/smoke مسدودکننده‌ای اجرا نمی‌کنند.
- روی branch فعلی و بدون ساخت branch جدید، یک health gate مشترک به هر ۱۲ deploy job اضافه شد. هر job پس از deploy از داخل host مقصد endpoint همان سرویس را حداکثر ۱۸ بار با فاصله پنج ثانیه بررسی می‌کند و در صورت ناسالم ماندن سرویس fail می‌شود.
- پوشش endpointها: Identity `5270/health`، OTP `5254/health`، Notification `5260/health`، Customer `5265/health`، Catalog `5267/health`، Basket `5269/health`، Order `5271/health`، Invoice `5272/health`، Payment `5273/health`، Gateway `5280/health` و SepidarGateway `5090/gateway/v1/api/Health`.
- YAML parse، تعداد ۱۲ build/۱۲ deploy/۱۲ health gate و validationهای محلی governance بررسی شده‌اند. در این گام push، pipeline trigger، deploy، merge یا mutation سرویس خارجی انجام نشده است.

## Blockers
- `MR-CI-001` (Closed for backend MR): pipeline 696 به‌علت DNS runner قبل از script fail شد؛ پس از reconcile alias و تایید pull واقعی، jobهای rerun شماره 6683، 6684 و 6685 همگی موفق شدند. ۱۲ build طبق قرارداد فقط بعد از merge روی `develop` اجرا می‌شوند. وضعیت تاریخی frontend pipeline 647 همچنان نیازمند readback بعد از backend deploy است.
- `BUILD-NUGET-001`: pipeline develop شماره 700 بعد از رفع TLS در restore به public `nuget-hosted` دسترسی نداشت. source به private `nuget-group` اصلاح شد؛ validation MR و اجرای مجدد buildهای develop برای بستن blocker باقی مانده است.
- `MR-MUTATION-001`: merge طبق roadmap approval جدا لازم دارد و در این فاز انجام نشده است. merge فرانت باید بعد از merge و deploy موفق بک‌اند انجام شود.
- `SEC-CRED-001`: credential خام در script/doc/CIهای موجود باید قبل از merge بسته یا با waiver صریح و owner/date ثبت شود.
- `DEPLOY-HEALTH-001`: بخش push بسته شد و health gate روی branch پرداخت remote قرار دارد؛ validation در GitLab و اجرای واقعی ۱۲ deploy job همچنان باز است.

## Merge Readiness
- local build/lint validation تازه برای backend و frontend پاس است.
- MRهای backend/frontend باز و mergeable هستند و feedback کاربری ثبت‌شده ندارند.
- merge readiness نهایی هنوز قابل اعلام نیست چون CI/MR checks pending هستند، approval merge وجود ندارد و `SEC-CRED-001` باز است.
