[English](./market-payment-profile-delivery-roadmap.md) | [Parent](../roadmap.fa.md)

# رودمپ تحویل، MR و تست پرداخت/پروفایل مارکت

## Endpoint / Definition of Done
- MR بک‌اند پرداخت/پروفایل مارکت ساخته، review، اصلاح و merge شده باشد.
- MR فرانت نیک‌پلاس برای پرداخت، نتیجه پرداخت، افزایش اعتبار، signup و profile edit ساخته، review، اصلاح و merge شده باشد.
- مقصد Nexus برای sourceها، dependencyها و imageهای درگیر endpoint canonical `nexus.example.invalid` است؛ Docker روی `:8083` و NuGet روی `:8081` و باید در evidence ثبت شود.
- همه جریان‌های backend و frontend این feature روی محیط تست deploy و smoke/e2e شده باشند.
- چرخه اصلاح -> تست -> MR update -> merge -> deploy تست -> smoke/e2e تا رسیدن به acceptance نهایی تکرار و ثبت شده باشد.
- هیچ secret خام، mutation خارجی، deploy، merge یا push بدون gate صریح انجام نشده باشد.

## سیاست فعلی Registry (2026-08-28)
- Corevia Bridge منبع حقیقت زیرساخت است: imageهای Docker از `nexus.example.invalid:8083` و NuGet از `http://nexus.example.invalid:8081/repository/nuget-group/index.json` استفاده می‌کنند.
- مسیرهای بازنشسته `192.0.2.2:8082`، `198.51.100.155:8082` و `18882` نباید در CI، build، deploy، Compose یا defaultهای helper فعال دیده شوند.
- یادداشت‌های تاریخی پایین فقط evidence قبلی هستند و این policy فعلی را override نمی‌کنند.
- قبل از بسته شدن بلاکر CI باید pull/readback از origin خود runner و یک pipeline جایگزین موفق ثبت شود.

## Roadmap Links
- Parent: [Market Roadmap Entrypoint](../roadmap.fa.md)
- Previous: [Market Payment/Profile Roadmap](../market-payment-profile-roadmap.fa.md)
- Next: TBD
- Depends On: [Corevia Standards](http://gitlab.example.invalid/corevia/standards/-/blob/develop/README.fa.md), [Market Payment/Profile Roadmap](../market-payment-profile-roadmap.fa.md), [Nikplus UI Checkout Contracts](http://gitlab.example.invalid/corevia/nikplus-ui/-/blob/develop/docs/specs/checkout-flow/contracts.fa.md)
- Updates: MR readiness, backend validation, frontend validation, Nexus readiness, test deploy, delivery evidence

## Follows
```yaml
follows:
  corevia_standards: corevia-standards@0.1.0
  roadmap_governance: roadmap-governance-standard@0.1.0
  roadmap_pattern: roadmap.create-or-update@0.1.0
  phase_execution: roadmap-phase.execute@0.1.0
```

## Purpose
این roadmap کار پیاده‌شده در backend و frontend را تا تحویل واقعی کنترل می‌کند. هدف ساخت feature جدید نیست؛ هدف رساندن branchهای backend/frontend به MR، merge، deploy تست و validation نهایی با evidence قابل audit است.

## Scope
- بررسی مقصد Nexus و registry/sourceهای dependency برای backend و frontend.
- تعیین وضعیت branchهای backend و frontend و آماده‌سازی MR بدون از دست دادن تغییرات موجود.
- اجرای build/test/source review backend برای checkout payment، wallet top-up، OTP/signup/profile، notification/reconciliation و runtime seed/config alignment.
- اجرای build/test/source review frontend برای checkout، payment result، wallet top-up، OTP signup و profile edit.
- ساخت یا تکمیل MRهای backend/frontend، ثبت لینک‌ها، بررسی reviewer feedback و اصلاح‌های لازم.
- deploy روی محیط تست و اجرای smoke/e2e business flowها.
- ثبت defect loop و بستن آن تا acceptance نهایی.

خارج از scope:
- feature جدید خارج از contractهای payment/profile موجود.
- تغییر مستقیم secret، Consul/Vault، Nexus، GitLab MR merge، deploy یا push بدون approval جدا.
- refactor ماژول‌فرست ارتباطات؛ آن در roadmap جداست.
- تغییر production بدون test evidence و approval جدا.

## Prerequisites
- `corevia-standards`, `corevia-market` و `corevia-nikplus-ui` در workspace در دسترس باشند.
- قبل از اجرای هر فاز، `roadmap-phase.execute` باید plan شود.
- اگر frontend روی `develop` بود، فقط بعد از تایید همین roadmap از `develop` pull گرفته و branch delivery ساخته شود؛ اگر روی branch فیچر با تغییرات محلی است، همان state باید حفظ و scope‌بندی شود.

## Configuration
- اجرای کنترل‌شده از `corevia-market/.corevia/operations/market-payment-profile-delivery-roadmap-phase.values.yaml` استفاده می‌کند.
- roadmap create/update از `corevia-market/.corevia/operations/market-payment-profile-delivery-roadmap.values.yaml` استفاده می‌کند.
- publish، deploy، commit/push، MR mutation، merge، Nexus/Consul/Vault mutation و عملیات مخرب gate جدا دارند.

## Pattern Detection Gate
Execution Pattern: `roadmap-phase.execute`
Execution Values: `corevia-market/.corevia/operations/market-payment-profile-delivery-roadmap-phase.values.yaml`

قبل از اجرای هر فاز، agent باید:
1. `git status --short --branch` را در `corevia-market` و `corevia-nikplus-ui` اجرا کند.
2. مقصدهای backend/frontend را برای endpointهای canonical Nexus scan کند و هر drift فعال `192.0.2.2:8082`، `198.51.100.155:8082` یا `18882` را گزارش کند.
3. `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-payment-profile-delivery-roadmap-phase.values.yaml` را اجرا کند.
4. اولین فاز باز، تغییرات local نامرتبط، فایل‌های پیشنهادی تغییر و validation plan را گزارش کند.
5. قبل از edit، commit/push، MR mutation، merge، deploy یا تغییر خارجی approval صریح بگیرد.

## Minimum Prompt Contract
برای شروع کنترل‌شده در context خالی، همین prompt کافی است:

```text
طبق Corevia Standard و roadmap زیر ادامه بده، فاز باز بعدی را plan کن و قبل از اجرا منتظر تایید بمان:
corevia-market/docs/roadmaps/services/market-payment-profile-delivery-roadmap.fa.md
```

اگر کاربر اجرای اولین فاز باز را در همان پیام تایید کرده باشد:

```text
طبق Corevia Standard و roadmap زیر ادامه بده. execute approved
corevia-market/docs/roadmaps/services/market-payment-profile-delivery-roadmap.fa.md
```

در این حالت agent فقط مجاز است اولین فاز باز را در مرز همان فاز اجرا کند. publish، deploy، push، MR mutation، merge، Nexus/Consul/Vault mutation و عملیات مخرب همچنان approval جدا می‌خواهند.

## Run / Usage
- Plan فاز: `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-payment-profile-delivery-roadmap-phase.values.yaml`
- Validate roadmap: `corevia-standards/bin/corevia-run validate --pattern roadmap.create-or-update --values corevia-market/.corevia/operations/market-payment-profile-delivery-roadmap.values.yaml`
- بعد از هر فاز، evidence همان فاز در docs/specs یا همین roadmap ثبت شود.

## Troubleshooting
- اگر frontend روی `develop` نیست و dirty است، pull/rebase انجام ندهید؛ اول تغییرات را scope‌بندی و در evidence ثبت کنید.
- اگر هر مقصد فعال registry/source خارج از endpointهای canonical باشد یا مسیر بازنشسته داشته باشد، تا اصلاح و verify شدن drift، MR/deploy را شروع نکنید.
- اگر build/test به network یا credential نیاز دارد، خطای sandbox/network را گزارش و approval جدا بگیرید.
- اگر MR موجود است، به‌جای ساخت MR جدید، همان MR را update/evidence کنید.

## Phases

### Phase 1 - Nexus and Branch Readiness Gate
Status: Completed

Outcome:
- مقصد Nexus و وضعیت branchهای backend/frontend برای شروع MR delivery قابل اعتماد و ثبت‌شده است.

Deliverables:
- گزارش Nexus target برای backend و frontend با تاکید بر Docker canonical `nexus.example.invalid:8083` و NuGet `:8081`
- گزارش وضعیت branch و dirty worktree در `corevia-market` و `corevia-nikplus-ui`
- تصمیم branch handling برای frontend: ادامه branch فیچر موجود یا ساخت branch از `develop`

Tasks:
- [x] `git status --short --branch` برای backend و frontend ثبت شود.
- [x] referenceهای Nexus/NPM/NuGet/Docker در backend scan و drift فعال endpointهای بازنشسته گزارش شود.
- [x] referenceهای Nexus/NPM/Docker در frontend scan و drift فعال endpointهای بازنشسته گزارش شود.
- [x] وضعیت frontend branch تعیین شود؛ اگر روی `develop` است، pull و branch ساختن فقط بعد از approval جدا انجام شود.
- [x] pre-MR delivery plan و validation matrix برای فازهای بعدی ثبت شود.

Acceptance:
- [x] هیچ MR/deploy قبل از ثبت Nexus target انجام نشده باشد.
- [x] وضعیت branch frontend بدون از دست دادن تغییرات local تعیین شده باشد.
- [x] driftهای Nexus اگر وجود دارند blocker یا remediation plan داشته باشند.

Verification:
- `rg` source scan برای `198.51.100.155`, `NEXUS`, `REGISTRY`, `NUGET_SOURCE`, `NEXUS_NPM_URL`
- `git status --short --branch` در `corevia-market` و `corevia-nikplus-ui`

Evidence:
- گزارش readiness فاز ۱ در `corevia-market/docs/specs/market-payment-profile-delivery-readiness.fa.md`

Notes:
- 2026-06-21: build jobهای تک‌سرویسی با API پیش‌فرض 1.43 در برابر daemon پلتفرم با حداقل API 1.44 fail شدند. چون tag جدیدتر Docker در Nexus موجود نیست، اصلاح سورسی همان `docker:24-dind` موجود را با `DOCKER_API_VERSION=1.44` اجرا می‌کند و stage/rule/job flow را تغییر نمی‌دهد.
- 2026-06-21: pipeline سه‌مرحله‌ای `develop` در validate قبل از script fail شد، چون image اجرای job از registry خصوصی HTTP یعنی `192.0.2.2:8082` pull می‌شد و Docker executor آن را HTTPS فرض می‌کرد. اصلاح سورسی، registry اجرای job را به endpoint TLSدار `nexus.example.invalid` جدا می‌کند؛ registry artifactهای سرویس‌ها همچنان `192.0.2.2:8082/corevia` می‌ماند.
- 2026-06-18: Phase 1 با approval run id `20260618-135357-91a897757b` اجرا شد. مقصدهای اصلی build/runtime backend و frontend با `198.51.100.155` هم‌راستا هستند، frontend روی branch فیچر dirty حفظ می‌شود و pull/branch جدید انجام نشد. blocker امنیتی credentialهای hard-coded در scriptهای sync/image برای فازهای MR readiness ثبت شد.

### Phase 2 - Backend MR Readiness
Status: Completed

Outcome:
- آمادگی MR بک‌اند ارزیابی شده، validationهای محلی feature evidence دارند و blockerهای باقی‌مانده به فاز اصلاحی مشخص منتقل شده‌اند.

Deliverables:
- backend build/test report
- source review report برای سرویس‌های درگیر
- MR checklist و لینک MR یا command plan ساخت MR

Tasks:
- [x] build/testهای هدفمند Basket, Order, Payment, Invoice, Customer, Identity, OTP و Notification اجرا یا دلیل عدم اجرا ثبت شود.
- [x] contractهای checkout/top-up/signup/profile/result/notification با source تطبیق داده شود.
- [x] runtime/config/seed alignment نسبت به roadmap قبلی review شود.
- [x] defectهای backend با severity و owner ثبت شود.
- [x] MR backend ساخته یا MR موجود تکمیل شود، فقط بعد از approval جدا برای mutation GitLab.

Acceptance:
- [x] نتیجه readiness بک‌اند با وضعیت blocker و فاز اصلاحی مشخص ثبت شده باشد.
- [x] همه تست‌های اجراشده و اجرا نشده evidence داشته باشند.
- [x] هیچ secret خامی در diff backend وجود نداشته باشد.

Verification:
- build/testهای dotnet هدفمند
- source review و diff review نسبت به base branch

Evidence:
- گزارش backend MR readiness در `corevia-market/docs/specs/market-payment-profile-backend-mr-readiness.fa.md`

Notes:
- 2026-06-18: Phase 2 با approval run id `20260618-135752-0d7f57e30b` اجرا شد. build هدفمند همه APIهای درگیر با `/p:UseSharedCompilation=false /m:1` پاس شد، diff/secret review پاس شد، و blocker `BE-MR-001` به Phase 3 منتقل شد: idempotency افزایش اعتبار فقط in-memory است. fix باید برای مسیر فعلی `SepidarRest` و از طریق shared `CacheService` انجام شود؛ config غیرحساس از Consul و secretهای Redis/cache از Vault از مسیر `AddConfigLoaderExtension(...)` خوانده شوند و appsettings/env فقط fallback باشند.

### Phase 3 - Backend Wallet Top-up Idempotency Remediation
Status: Completed

Outcome:
- blocker `BE-MR-001` بدون دور زدن معماری رفع شده است: افزایش اعتبار کیف پول روی مسیر `SepidarRest` idempotency پایدار و مشترک دارد.

Deliverables:
- توسعه contract shared `CacheService` برای atomic create-if-absent در صورت نبودن قابلیت فعلی، با Redis provider به‌عنوان مسیر معتبر runtime
- توسعه متناظر `corevia-kit/packages/Cache` برای جلوگیری از drift بین shared extension مارکت و Corevia Kit
- استفاده OrderService از shared cache برای `TopUpIntentId` بدون direct Redis client
- mapping و evidence config/secret لازم در Consul/Vault برای OrderService cache runtime
- build/source/secret review بعد از fix

Tasks:
- [x] contract فعلی `shared/CacheService` و `corevia-kit/packages/Cache` بررسی شود؛ اگر atomic create-if-absent ندارد، interface و implementationها با API استاندارد همگام توسعه داده شود. مسیر runtime معتبر باید Redis provider باشد و semantics آن باید معادل `SET key value NX EX/PX ttl` باشد؛ Memory فقط parity برای local/test است.
- [x] `CreateWalletTopUpOrderCommandHandler` از `ConcurrentDictionary` به shared CacheService منتقل شود و کلید `order:wallet-topup:intent:{TopUpIntentId}` با TTL کانفیگ‌شده استفاده کند.
- [x] هیچ وابستگی مستقیم به `StackExchange.Redis` یا Redis client داخل OrderService اضافه نشود.
- [x] configهای غیرحساس cache و TTL از Consul و fallbackهای پایین‌تر خوانده شوند؛ secretهای Redis/cache از Vault خوانده شوند.
- [x] اگر keyهای Consul/Vault لازم وجود ندارند، plan و readback آنها ثبت شود و mutation Consul/Vault فقط با approval جدا انجام شود.
- [x] buildهای OrderService، PaymentService و بسته‌های Cache در `corevia-market`/`corevia-kit` و source/secret review تکرار شود.

Acceptance:
- [x] retry با همان `TopUpIntentId` بعد از restart یا روی instance دیگر order/quotation جدید نسازد.
- [x] OrderService فقط abstraction رسمی `shared/CacheService` را مصرف کند و direct Redis نداشته باشد.
- [x] عملیات idempotency در محیط runtime از Redis provider انجام شود و نه Memory/in-process cache.
- [x] contract و رفتار متناظر Cache در Corevia Kit با shared CacheService مارکت همگام باشد.
- [x] مسیر load config/secret با `AddConfigLoaderExtension(...)` و Consul/Vault-first حفظ شده باشد.
- [x] نبود secret خام در diff و docs جدید تایید شود.
- [x] blocker `BE-MR-001` در گزارش backend MR readiness بسته شود.

Verification:
- `rg -n "StackExchange.Redis|ConnectionMultiplexer|IDatabase" OrderService -S`
- build هدفمند `OrderService` و `PaymentService` با `/p:UseSharedCompilation=false /m:1`
- build هدفمند Cache packages در `corevia-market/shared/CacheService` و `corevia-kit/packages/Cache`
- source review shared `CacheService`، Corevia Kit Cache و `CreateWalletTopUpOrderCommandHandler`
- readback یا documented blocker برای Consul/Vault keyهای لازم

Evidence:
- آپدیت `corevia-market/docs/specs/market-payment-profile-backend-mr-readiness.fa.md`

Notes:
- 2026-06-18: Phase 3 remediation در سطح source برای `BE-MR-001` انجام شد. Market shared `CacheService` و Corevia Kit Cache اکنون `TrySetAsync<T>` دارند؛ Redis providerها آن را با semantics اتمیک `SET NX` و TTL پیاده می‌کنند و Memory providerها فقط parity برای local/test هستند. idempotency افزایش اعتبار کیف پول در OrderService قبل از ساخت order/quotation در مسیر SepidarRest، کلید `order:wallet-topup:intent:{TopUpIntentId}` را از shared cache claim می‌کند و هیچ وابستگی مستقیم Redis داخل OrderService اضافه نشده است. buildهای هدفمند و source review پاس شد. هیچ mutation روی Consul/Vault، deploy، MR mutation، publish یا provisioning runtime انجام نشد؛ readback/provisioning Consul/Vault gate جدا قبل از deploy باقی می‌ماند.

Historical empty-context prompt from Phase 3, superseded by the Phase 5 CI/CD-only prompt below:
```text
این prompt قدیمی را برای ادامه فعلی استفاده نکن. برای ادامه فعلی فقط از `Current Critical Context` و `Next Execution Step` فاز ۵ استفاده کن:
corevia-market/docs/roadmaps/services/market-payment-profile-delivery-roadmap.fa.md

Phase 5 تنها فاز فعال است؛ deploy باید فقط از GitLab CI/CD plan شود و همه سرویس‌های backend aggregate باید redeploy شوند.
```

### Phase 4 - Frontend MR Readiness
Status: Completed

Outcome:
- frontend branch برای MR آماده است و validationهای UI/payment/profile پاس یا با defectهای ثبت‌شده مشخص است.

Deliverables:
- frontend build/lint/test report
- source review report برای checkout/result/top-up/signup/profile
- MR checklist و لینک MR یا command plan ساخت MR

Tasks:
- [x] تغییرات local/untracked فازهای UI scope‌بندی شود.
- [x] `npm run build` و lintهای هدفمند اجرا یا دلیل عدم اجرا ثبت شود.
- [x] routeها و proxyهای checkout/result/top-up/signup/profile با contract بک‌اند تطبیق داده شود.
- [x] defectهای frontend با severity و owner ثبت شود.
- [x] MR frontend ساخته یا MR موجود تکمیل شود، فقط بعد از approval جدا برای mutation GitLab.

Acceptance:
- [x] frontend MR بدون defect blocker شناخته‌شده آماده review باشد.
- [x] هیچ مسیر UI برای تغییر person type وجود نداشته باشد.
- [x] dependency/build sourceها از endpointهای canonical Nexus استفاده کنند.

Verification:
- `npm run build`
- lint هدفمند برای فایل‌های تغییرکرده
- source review و diff review نسبت به base branch

Evidence:
- `corevia-nikplus-ui/docs/specs/checkout-flow/phase-4-test-report.fa.md`

Notes:
- 2026-06-18: validation آمادگی MR فرانت انجام شد. `npm run build` پاس شد؛ lint هدفمند فایل‌های checkout/result/top-up/signup/profile/proxy بعد از format fix محدود پاس شد. `npm run lint` کامل همچنان به‌دلیل debt تاریخی کل repo fail می‌شود و در evidence فرانت ثبت شده است. signup/profile مسیر mutation برای person type ندارند و proxyهای `Me/Customer` اکنون فیلدهای contract را allowlist می‌کنند تا فیلدهای اضافه مثل `customerType` عبور نکند. dependency/build sourceها برای Nexus `198.51.100.155` بازبینی شد. هیچ mutation روی GitLab MR، deploy، publish یا Consul/Vault انجام نشد.
- 2026-06-21: checkbox ساخت/تکمیل MR فرانت بسته شد چون MR فرانت در Phase 5 با approval جدا ساخته شده است: `http://gitlab.example.invalid/corevia/nikplus-ui/-/merge_requests/2`. ادامه review/merge/deploy فرانت همچنان در Phase 5 کنترل می‌شود و تا deploy موفق بک‌اند متوقف است.

### Phase 5 - MR Review, Fix, and Merge Loop
Status: In Progress

Outcome:
- feedbackهای review backend/frontend بسته شده و MRها با evidence قابل merge هستند.

Deliverables:
- لیست review feedback و پاسخ/اصلاح
- تست مجدد بعد از هر اصلاح
- merge readiness checklist برای backend و frontend

Tasks:
- [x] feedbackهای backend MR triage و اصلاح شود.
- [ ] feedbackهای frontend MR triage و اصلاح شود؛ merge/deploy فرانت فقط بعد از backend aggregate deploy موفق مجاز است.
- [x] build/testهای متاثر بعد از اصلاح‌ها تکرار شود.
- [x] بلاکر private peer سرور ۱۵۵ برای aggregate deploy از مسیر Corevia Standard/Corevia Bridge رفع و verify شود.
- [ ] approvalهای لازم برای merge گرفته شود.
- [ ] merge فقط بعد از approval جدا انجام شود.
- [ ] backend aggregate deploy روی مسیر private `192.0.2.28` اجرا و health/smoke آن ثبت شود.

Acceptance:
- [ ] defect blocker باز وجود نداشته باشد.
- [x] MRها بعد از آخرین اصلاح validation تازه داشته باشند.
- [x] platform بتواند از مسیر خصوصی به SSH سرور ۱۵۵ برسد: `192.0.2.28:22`.
- [x] [Historical — superseded 2026-08-28] سرور ۱۵۵ توانسته بود از peer خصوصی به مسیر بازنشسته Nexus Docker یعنی `192.0.2.2:8082` برسد.
- [ ] سرور ۱۵۵ بتواند به endpoint canonical Nexus Docker یعنی `nexus.example.invalid:8083` برسد.
- [ ] سرور ۱۵۵ بتواند به endpoint canonical Nexus Docker یعنی `nexus.example.invalid:8083` برسد.
- [ ] frontend MR/merge/deploy تا بعد از backend aggregate deploy موفق متوقف بماند.

Verification:
- CI/MR checks و validationهای محلی متاثر
- Corevia Standard/Bridge evidence برای VPN peer، host WireGuard client، access baseline، registry IP compatibility proxy و platform-to-peer TCP probe
- plan و اجرای کنترل‌شده فقط از مسیر GitLab CI/CD؛ deploy مستقیم با `scripts/docker-deploy/deploy.sh` مجاز نیست مگر approval صریح جدا
- health smoke همه سرویس‌های backend از مسیر private بعد از deploy

Evidence:
- گزارش MR review/fix/merge loop در `corevia-market/docs/specs/market-payment-profile-mr-review-fix-merge-loop.fa.md`
- `corevia-bridge/.work/reports/vpn-access-baseline/20260621-092107.json`
- `corevia-bridge/.work/reports/registry-ip-compat-proxy/20260621-092523.json`
- `corevia-bridge/.work/reports/vpn-host-wireguard-client/20260621-092531.json`
- `corevia-bridge/.work/reports/host-port-preflight/20260621-092917.json`

Notes:
- 2026-06-18: Phase 5 با approval کاربر شروع شد. بعد از فعال شدن VPN، read-only GitLab API پروژه‌های backend/frontend را readback کرد اما برای branchهای feature هر دو repo نتیجه `NO_OPEN_MR` بود. با approval جدا commit/push انجام شد و MRهای backend/frontend ساخته شدند: backend `http://gitlab.example.invalid/corevia/market/-/merge_requests/46` و frontend `http://gitlab.example.invalid/corevia/nikplus-ui/-/merge_requests/2`. readback نشان داد هر دو MR باز، mergeable، بدون conflict و بدون user note هستند، اما pipelineها pending هستند. validation محلی تازه انجام شد: buildهای OrderService و PaymentService پاس شدند، lint هدفمند فرانت ابتدا fail شد، روی فایل‌های feature با `eslint --fix` و patch محدود اصلاح شد، سپس lint هدفمند و `npm run build` پاس شدند. blockerهای باز: `MR-CI-001` برای pending بودن pipelineها، `MR-MUTATION-001` برای merge approval جدا، و `SEC-CRED-001` برای credential خام موجود در script/doc/CIهای قدیمی.
- 2026-06-19: feedback runtime/config بسته شد. `ConfigLoaderExtension` دیگر در نبود `CONFIG_CENTER_PREFIX`/`SECRET_STORE_PATH` به مسیر اشتباه notification-service fallback نمی‌کند و appsettings/env را به عنوان fallback حفظ می‌کند؛ نسخه آن به `1.1.2` bump و README/specهای دو زبانه به‌روز شد. counterpart کیت هم در `corevia-kit` روی branch `feature/kit-configloader-standalone-fallback` با commit `6e58d84` sync شد و `Corevia.Kit.ConfigLoader.Core` به `1.0.1` bump شد؛ push/MR کیت gate جدا دارد. `CacheExtension` مارکت به `1.1.0` bump شد و counterpartهای کیت Cache (`Abstractions`, `Core`, `Providers.Memory`, `Providers.Redis`) نیز به `1.1.0` bump شدند. `OrderService.Api/.env.example` برای bootstrap providerها و base URL fallbackها اضافه شد و metadata نسخه runtime سرویس به `1.2.11` bump شد. Consul برای payment/order readback شد و keyهای غیرحساس wallet top-up در order-service upsert شدند؛ readback نهایی Consul برای payment/order و Vault key inventory برای keyهای لازم این فاز `missing=none` بود. Payment `EnsureCreatedAsync` ندارد اما create-database behavior با `CREATE DATABASE` + `MigrateAsync` حفظ شده است؛ `EnsureCreatedAsync` فقط در BasketService خارج از scope این MR دیده شد. readback بعد از push نشان داد backend pipeline `649` و frontend pipeline `647` هنوز pending هستند. merge فرانت باید بعد از merge و deploy موفق بک‌اند بماند.
- 2026-06-21: [Historical — superseded 2026-08-28] آخرین وضعیت workspace بررسی شد: `corevia-market` روی `feature/migration-market` clean بود و `corevia-nikplus-ui` روی `feature/nikplus-market-payment-profile-ui-roadmap` clean بود. بلاکر `NET-155-PEER-001` از مسیر Corevia Standard/Corevia Bridge رفع و evidence آن موجود بود. WireGuard سرور ۱۵۵ با private IP `192.0.2.28/32` بالا بود، ۱۵۵ به مسیر بازنشسته `192.0.2.2:8082` می‌رسید، registry compatibility proxy با `192.0.2.2:8082 -> 192.0.2.2:8083` verified بود، و platform به `192.0.2.28:22` probe موفق داشت. backend aggregate deploy هنوز انجام نشده بود.
- 2026-06-21: مسیر ادامه Phase 5 به CI/CD محدود شد. اجرای مستقیم `scripts/docker-deploy/deploy.sh` برای این فاز drift محسوب می‌شود. deploy باید از GitLab CI/CD و با jobهای build/deploy سرویس‌ها انجام شود؛ همه سرویس‌های backend این aggregate باید مجدداً deploy شوند، نه فقط سرویس‌های تغییرکرده. اگر CI/CD فعلی job aggregate واحد ندارد، plan باید اجرای همه manual deploy jobهای per-service را با ترتیب امن و variable overrideهای خصوصی تعریف کند و قبل از trigger هر job متوقف شود.
- 2026-06-21: بعد از fail شدن pipeline MR به‌دلیل diff تاریخی branch قبلی، تغییر Phase 5 روی branch تمیز `feature/backend-aggregate-ci` از آخرین `develop` منتقل شد. archive محلی branch قبلی برای جلوگیری از گم‌شدن commitها حفظ شده است. هنوز pipeline aggregate یا deploy انجام نشده است.
- 2026-06-21: [Historical — superseded 2026-08-28] مقصد artifact نهایی Phase 5 برابر repository `docker-internal-hosted` در Nexus پلتفرم، endpoint `192.0.2.2:8082` و namespace اجباری `corevia` ثبت شده بود. مقصد فعال اکنون `nexus.example.invalid:8083/corevia/<service>:<version>` است و credential فقط از runtime/CI خوانده می‌شود.
- 2026-06-23: تمام ۲۵ commit ادامه‌ی CI/Phase 5 از `fix/docker-api-1-44` با fast-forward وارد `feature/market-payment-profile-roadmap` شد. سپس health gate مشترک برای هر ۱۲ deploy job اضافه، validate و به remote push شد تا endpoint سلامت سرویس متناظر از host مقصد بررسی و failure به‌صورت blocking ثبت شود. pipeline trigger و deploy همچنان گیت جدا دارند.
- 2026-06-23: pipeline MR شماره ۵۹ با شناسه 696 در هر دو job اعتبارسنجی قبل از script و با `runner_system_failure` fail شد، چون Docker daemon runner دامنه `nexus.example.invalid` را resolve نمی‌کرد. alias سورس‌شده `192.0.2.2 nexus.example.invalid` روی platform-01 reconcile شد و pull واقعی helper image و `alpine:ssh` هر دو پاس شدند؛ commit evidence بعدی pipeline را retrigger می‌کند.
- 2026-06-23: rerun پس از remediation با jobهای 6683، 6684 و 6685 کامل شد و هر سه job validation/merge-check موفق بودند. runner DNS/image blocker بسته است. طبق قرارداد CI، ۱۲ build فقط بعد از merge روی `develop` اجرا می‌شوند و در MR job build وجود ندارد.
- 2026-06-23: [Historical evidence] pipeline develop شماره 700 پس از عبور از TLS registry در اولین build به `NU1301` خورد؛ `NuGet.config` هنوز public `198.51.100.155:8081/nuget-hosted` را مصرف می‌کرد و build arg مربوط به `NUGET_SOURCE` در Dockerfileها استفاده نمی‌شد. source و CI بعداً با feed خصوصی همگام شدند؛ feed canonical فعلی `nexus.example.invalid:8081/nuget-group` است.
- 2026-06-27: smoke پرداخت آنلاین در checkout بلاکر `CUST-BYPHONE-001` را نشان داد: BasketService درست به CustomerService وصل می‌شد، اما `GET /v1/api/Customer/ByPhone/{phone}` روی hydrate کامل مشتری از SepidarGateway منتظر می‌ماند و از timeout کلاینت Customer در Basket عبور می‌کرد. remediation در CustomerService نسخه `1.3.4` است: lookup پیش‌فرض `fresh=false` مبتنی بر cache می‌ماند و فقط `fresh=true` صریح اجازه hydrate کامل از SepidarGateway دارد.

قانون گزارش‌دهی به کاربر در Phase 5:
- گزارش‌ها باید کوتاه، ساده و انسانی باشند؛ جزئیات فایل‌ها، jobها و پیاده‌سازی فقط وقتی گفته شوند که برای تصمیم کاربر لازم باشند یا خود کاربر بخواهد.
- قبل از هر approval فقط روشن بگو: چه کاری می‌خواهم انجام دهم، نتیجه مورد انتظار چیست، چه کارهایی فعلاً انجام نمی‌شوند، و این approval دقیقاً کدام mutation را پوشش می‌دهد.
- approvalها را با هم ترکیب نکن. edit، push، pipeline/job trigger، deploy، merge و mutation سرویس‌های خارجی هرکدام gate جدا دارند.
- گزارش پایان هر گام فقط شامل کار انجام‌شده، نتیجه، مورد باقی‌مانده و approval بعدی باشد.
- قالب پیش‌فرض گزارش approval حداکثر چند جمله یا یک فهرست کوتاه و قابل فهم باشد.

Current Critical Context:
- Phase 5 تنها فاز فعال این roadmap است. Phase 4 کامل است و به‌خاطر checkbox باز نباید دوباره انتخاب شود.
- peer/network blocker بسته شده است، ولی backend aggregate deploy و health/smoke بعد از آن هنوز باز است.
- مسیر deploy فقط GitLab CI/CD است. اجرای مستقیم deploy script محلی، SSH مستقیم از workspace، یا `scripts/docker-deploy/deploy.sh` برای این گام ممنوع است مگر کاربر صریحاً همان را approve کند.
- برای ادامه فعلی، ساخت pattern جدید Corevia Standard/Corevia Bridge لازم نیست مگر کاربر صریحاً درخواست کند.
- مسیر deploy backend در CI/CD باید private باشد: `DEPLOY_SERVER=192.0.2.28` برای سرور ۱۵۵. public `198.51.100.155` target اصلی aggregate deploy نباشد.
- registry در CI/CD باید endpoint canonical باشد: `REGISTRY=nexus.example.invalid:8083`. هر reference فعال به `192.0.2.2:8082`، `198.51.100.155:8082` یا `18882` بلاکر است و باید قبل از trigger حذف شود.
- repository مقصد داخل Nexus پلتفرم `docker-internal-hosted` است و namespace اجباری imageها `REGISTRY_NAMESPACE=corevia` است. نام نهایی هر artifact باید `nexus.example.invalid:8083/corevia/<service>:<version>` باشد؛ tag `latest` برای این rollout مجاز نیست.
- همه سرویس‌های backend aggregate باید مجدداً deploy شوند، حتی اگر فقط بخشی از source تغییر کرده باشد.
- frontend MR/merge/deploy فقط بعد از backend aggregate deploy موفق و evidence قابل audit مجاز است.
- تاریخچه CI و health gate هر ۱۲ deploy job اکنون داخل branch پرداخت remote است؛ تغییر موجود کاربر در `scripts/otp-reader/read.sh` جدا حفظ شده است.
- pipeline backend روی `develop` همان سه stage قبلی را حفظ می‌کند: validate با دو job موجود، build با ۱۲ job جدا برای تک‌تک سرویس‌های Market و deploy با ۱۲ job دستی جدا. aggregate تک‌job در این flow وجود ندارد.
- بلاکر `CUST-BYPHONE-001` باید merge شود و قبل از تکرار e2e پرداخت آنلاین checkout داخل candidate deploy بک‌اند قرار بگیرد.

Next Execution Step:
- MR branch پرداخت را ایجاد/readback کن و pipeline آن را تا پاس شدن validation/buildها دنبال و اصلاح کن.
- بعد از تایید MR جدید، branch remote قبلی `feature/migration-market` را حذف و archive محلی را حفظ کن؛ merge انجام نده.
- بعد از merge، pipeline معمول `develop` باید دو validate و ۱۲ build جدا را اجرا کند؛ فلگ `BACKEND_AGGREGATE_DEPLOY` دیگر در این flow استفاده نمی‌شود.
- پس از موفقیت همه buildها، ۱۲ manual deploy جدا را با gate اجرای deploy و ترتیب مصوب اجرا کن؛ health هر سرویس بعد از deploy متناظر ثبت شود.
- deploy واقعی فقط با approval جدا مجاز است و باید از GitLab CI/CD انجام شود، نه deploy script محلی.
- service set الزامی برای redeploy کامل Market: `identity-service`, `otp-service`, `notification-service`, `customer-service`, `catalog-service`, `basket-service`, `order-service`, `invoice-service`, `payment-service`, `gateway`, `sepidar-gateway`.
- smoke بعد از deploy باید endpoint متناظر هر سرویس را از host مقصد یا مسیر private ثبت کند؛ پورت‌های سرویس‌ها شامل `5270`, `5254`, `5260`, `5265`, `5267`, `5269`, `5271`, `5272`, `5273`, `5274`, `5280`, `5090` هستند.
- اگر CI/CD فعلی برای همه سرویس‌ها deploy job یا override خصوصی کافی ندارد، قبل از هر تغییر runtime/CI مسیر را read-only کشف کن و plan را به‌روز کن؛ deploy، trigger، push یا sync بدون approval جدا انجام نشود.

Empty-context prompt برای ادامه بدون drift:
```text
در `/Volumes/Personal/Projects/corevia` ادامه بده.

فقط Phase 5 از roadmap زیر فعال است و فازهای Completed را دوباره اجرا نکن:
corevia-market/docs/roadmaps/services/market-payment-profile-delivery-roadmap.fa.md

از `Current Critical Context` و `Next Execution Step` شروع کن. گام بعدی فقط plan/dry-run برای backend aggregate deploy روی target خصوصی `192.0.2.28` با registry `nexus.example.invalid:8083` و namespace برابر `corevia` است.

نکته مهم: deploy باید با GitLab CI/CD انجام شود و همه سرویس‌های backend aggregate باید مجدداً deploy شوند. سراغ `scripts/docker-deploy/deploy.sh`، SSH مستقیم یا deploy محلی نرو مگر من صریحاً همان مسیر را approve کنم. ابتدا فقط CI/CD plan بده: jobها، ترتیب اجرای manual deployها، variable overrideهای `DEPLOY_SERVER=192.0.2.28` و `REGISTRY=nexus.example.invalid:8083`، و health/smoke plan. قبل از هر mutation منتظر تایید بمان. deploy واقعی، pipeline/job trigger، push، merge، MR mutation، Consul/Vault/Nexus mutation و عملیات مخرب approval جدا می‌خواهند. ساخت pattern جدید Corevia Standard/Corevia Bridge لازم نیست مگر صریحاً بگویم.
```

### Phase 6 - Test Deploy and End-to-End Validation
Status: Planned

Outcome:
- backend و frontend merge‌شده روی محیط تست deploy و جریان‌های business end-to-end تایید شده‌اند.

Deliverables:
- deploy test report
- e2e/smoke report
- defect loop report تا acceptance نهایی

Tasks:
- [ ] image/packageهای backend و frontend روی Nexus canonical (`nexus.example.invalid`، Docker `:8083` و NuGet `:8081`) publish شده یا وجودشان تایید شود.
- [ ] deploy تست backend انجام و health/readiness بررسی شود.
- [ ] deploy تست frontend انجام و routeهای کاربر بررسی شود.
- [ ] checkout با Decapost پس‌کرایه و پرداخت آنلاین تا result تست شود.
- [ ] wallet top-up از پروفایل تا result تست شود.
- [ ] OTP signup برای شماره ناشناس و profile edit با person type read-only تست شود.
- [ ] notification/reconciliation smoke برای پرداخت موفق/ناموفق بررسی شود.
- [ ] defectهای deploy/e2e اصلاح و چرخه تا پاس نهایی تکرار شود.

Acceptance:
- [ ] همه flowهای payment/profile روی test environment پاس باشند یا exceptionهای پذیرفته‌شده با owner/date ثبت شده باشند.
- [ ] deploy تست از endpointهای canonical Nexus استفاده کرده باشد.
- [ ] تحویل نهایی آماده اعلام به stakeholder باشد.

Verification:
- smoke/e2e دستی یا خودکار روی محیط تست
- health checks سرویس‌ها و frontend route checks

Evidence:
- گزارش test deploy و e2e delivery در docs/specs

## Validation / Verification
- values مربوط به `roadmap.create-or-update` پاس شود.
- values مربوط به `roadmap-phase.execute` plan تولید کند.
- لینک به roadmap backend و frontend برقرار باشد.
- فایل‌های انسانی جفت فارسی/انگلیسی داشته باشند.
- Nexus target قبل از MR/deploy evidence داشته باشد.

## Update Policy
Allowed:
- افزودن defect loop یا phase اصلاحی با evidence.
- اصلاح لینک MR، وضعیت فاز و گزارش تست.
- ثبت blockerهای Nexus/CI/deploy بدون mutation خارجی.

Requires explicit approval:
- `git pull`, branch creation when dirty, commit, push, MR create/update, MR merge.
- publish image/package، deploy، تغییر runtime config، Consul/Vault/Nexus mutation.
- حذف یا revert تغییرات existing.

## Metadata
- Last Updated: 2026-06-27
- Status: Active
- Version: 0.1.2

## Change Log
- 2026-06-27: سخت‌سازی callback سپ در PaymentService اضافه شد: `SEP_CALLBACK_URL` مالک `RedirectUrl` پذیرنده از Vault/env است، `PAYMENT_RECEIPT_URL` مالک redirect UI بعد از callback است، callback سپ بعد از ثبت موفقیت/شکست با `303 See Other` redirect می‌کند، و `PAYMENT_APP_VERSION` به `1.0.21` bump شد. readback در Vault برای `prd/payment-service` وجود هر دو کلید جدید را بدون نمایش مقدار تأیید کرد. ترتیب routeهای Ocelot اصلاح شد تا `/Payment/Callback/*` عمومی قبل از `/Payment/{everything}` احراز هویت‌شده match شود.
- 2026-06-27: remediation مسیر داغ checkout اضافه شد: `OrderService` سفارش محلی cache-backed را فوری برمی‌گرداند و Quotation سپیدار را غیرهمزمان با metadataهای `ProviderOrderId` و وضعیت sync ثبت می‌کند؛ `PaymentService` در verify قبل از ساخت invoice مدت کوتاهی منتظر `ProviderOrderId` syncشده می‌ماند. نسخه‌ها به `ORDER_APP_VERSION=1.2.14` و `PAYMENT_APP_VERSION=1.0.20` bump شدند؛ buildهای هدفمند محلی با assets کپی‌شده `obj` پاس شدند چون restore تازه در worktree ایزوله گیر می‌کرد.
- 2026-06-27: remediation جستجوی تلفن CustomerService برای checkout و بلاکر `CUST-BYPHONE-001` اضافه شد؛ deploy همچنان gated است.
- 2026-06-23: تاریخچه branch داکر/CI با branch پرداخت fast-forward شد و health gate مسدودکننده برای هر ۱۲ deploy job بک‌اند اضافه شد.
- 2026-06-21: API مورد استفاده Docker client در ۱۲ build job روی 1.44 تثبیت شد؛ image موجود Nexus و تعداد/flow jobها ثابت ماند.
- 2026-06-21: برداشت اشتباه سه job اصلاح شد؛ pipeline به سه stage قبلی با دو validation و build/deploy جدا برای هر ۱۲ سرویس Market بازگشت و فقط endpoint/namespace رجیستری در همان flow اصلاح شد.
- 2026-06-21: registry image اجرای CI از registry خصوصی artifactها جدا شد تا Docker executor از endpoint TLSدار pull کند و build/push/deploy برنامه روی endpoint private باقی بماند.
- 2026-06-21: معماری pipeline backend روی `develop` به سه job قطعی validate/build/deploy محدود شد؛ build و deploy هر ۱۱ سرویس را پوشش می‌دهند، health داخل deploy است و jobهای تک‌سرویسی قدیمی از این pipeline حذف منطقی شدند.
- 2026-06-21: مقصد artifact روی `docker-internal-hosted` پلتفرم با namespace اجباری `corevia/<service>:<version>` تثبیت شد و `latest` از aggregate publish حذف شد.
- 2026-06-21: تغییر Phase 5 به branch تمیز از آخرین `develop` منتقل شد تا diff تاریخی MR قبلی وارد validation نشود؛ archive محلی برای حفظ همه commitها باقی ماند.
- 2026-06-21: تغییر CI با pipeline skip روی branch فیچر push شد؛ MR creation/readback گام بعدی و merge همچنان gated است.
- 2026-06-21: پیاده‌سازی local CI برای build/deploy/smoke کامل backend aggregate ثبت شد؛ commit، push و اجرا همچنان gate جدا دارند.
- 2026-06-21: قانون گزارش‌دهی ساده و انسانی برای درخواست approval و گزارش پایان گام‌های Phase 5 اضافه شد.
- 2026-06-21: roadmap cleanup انجام شد؛ Phase 4 checkbox MR فرانت بسته شد، Phase 5 به عنوان تنها فاز فعال مشخص شد، Next Execution Step برای backend aggregate deploy private اضافه شد، و prompt context خالی کوتاه/قطعی شد.
- 2026-06-21: ادامه Phase 5 به CI/CD محدود شد؛ deploy مستقیم با script محلی drift محسوب می‌شود و backend aggregate باید با redeploy کامل همه سرویس‌ها از GitLab CI/CD انجام شود.
- 2026-06-21: آخرین وضعیت Phase 5 ثبت شد؛ بلاکر private peer سرور ۱۵۵ بسته است و گام بعدی backend aggregate deploy از مسیر private `192.0.2.28` است.
- 2026-06-18: فاز اصلاحی backend wallet top-up idempotency اضافه شد تا blocker `BE-MR-001` با shared CacheService، Consul/Vault-first و مسیر SepidarRest رفع شود.
- 2026-06-18: Phase 2 backend MR readiness assessment تکمیل شد و blocker idempotency افزایش اعتبار به Phase 3 منتقل شد.
- 2026-06-18: Phase 1 readiness تکمیل شد و evidence مقصد Nexus، وضعیت branchها و validation matrix ثبت شد.
- 2026-06-18: ایجاد roadmap تحویل MR/test/deploy برای backend و frontend پرداخت/پروفایل مارکت.

## Ownership
Product Engineering
