[English](./market-module-first-communication-roadmap.md) | [Parent](../roadmap.fa.md)

# رودمپ اصلاح ارتباطات ماژول‌فرست مارکت

## Endpoint / Definition of Done
- هیچ لایه domain/application به HTTP API، URL، service discovery یا implementation سرویس دیگر وابسته نباشد.
- ارتباط بین bounded contextها فقط از طریق contract/port انجام شود.
- distributed Market و ApiExposer از یک contract model مشترک استفاده کنند.
- distributed composition از adapterهای HTTP/event استفاده کند و ApiExposer modular monolith از adapterهای in-process.
- providerهای accounting و customer data قابل تعویض باشند؛ مثل `SepidarRest` امروز و `SepidarDB` در آینده.
- وابستگی به `shared/*` با packageهای `Corevia.Kit.*` از Nexus platform جایگزین شود.
- repoها برای جداسازی از monorepo آماده باشند.

## Roadmap Links
- Parent: [Market Roadmap Entrypoint](../roadmap.fa.md)
- Previous: [Market Payment/Profile Roadmap](../market-payment-profile-roadmap.fa.md)
- Next: TBD
- Depends On: [Corevia Standards](http://gitlab.example.invalid/corevia/standards/-/blob/develop/README.fa.md), [Market Payment/Profile Decision Log](../../decisions/market-payment-profile-decision-log.fa.md), Corevia Kit packages
- Updates: BasketService, OrderService, PaymentService, InvoiceService, CustomerService, CatalogService, IdentityService, OTPService, NotificationService, ApiExposer, Corevia Kit adoption

## Follows
```yaml
follows:
  corevia_standards: corevia-standards@0.1.0
  roadmap_governance: roadmap-governance-standard@0.1.0
  roadmap_pattern: roadmap.create-or-update@0.1.0
  phase_execution: roadmap-phase.execute@0.1.0
```

## Purpose
این roadmap مسیر معماری تمیز را از مسیر سریع پرداخت جدا می‌کند. هدف این است که Market فعلی، ApiExposer آینده و repoهای جدا همگی روی قراردادهای ماژول‌فرست و adapterهای قابل تعویض بنا شوند.

## Scope
- inventory کامل ارتباط‌های بین سرویس‌ها و assembly referenceهای integration event.
- تعریف decisionهای module-first communication، composition adapter و event/outbox.
- تعریف packageهای contract بین bounded contextها.
- ساخت adapterهای distributed و in-process برای compositionهای مختلف.
- آماده‌سازی ApiExposer modular monolith برای Customer، Catalog، Order و Invoice.
- استانداردسازی providerهای SepidarRest/SepidarDB.
- جایگزینی `shared/*` با `Corevia.Kit.*`.
- readiness برای جدا شدن repoها.

خارج از scope:
- بستن سریع payment/profile business؛ آن در [payment roadmap](../market-payment-profile-roadmap.fa.md) انجام می‌شود.
- publish، deploy، migration خارجی یا تغییر Nexus بدون gate جدا.
- تغییر provider production بدون decision و verification جدا.

## Prerequisites
- `corevia-standards` و valuesهای roadmap-phase در workspace در دسترس باشند.
- قبل از refactor اجرایی، decisionهای معماری وابسته در همین roadmap یا decision log ثبت شوند.

## Configuration
- اجرای کنترل‌شده از `corevia-market/.corevia/operations/market-module-first-communication-roadmap-phase.values.yaml` استفاده می‌کند.
- publish، deploy، migration خارجی، Nexus mutation و commit/push gate جدا دارند.

## Pattern Detection Gate
Execution Pattern: `roadmap-phase.execute`
Execution Values: `corevia-market/.corevia/operations/market-module-first-communication-roadmap-phase.values.yaml`

قبل از اجرای هر فاز، agent باید `corevia-run plan --pattern roadmap-phase.execute` را اجرا کند، فاز باز را گزارش کند و منتظر تایید بماند.

## Minimum Prompt Contract
برای شروع در context خالی:

```text
طبق Corevia Standard و roadmap زیر ادامه بده، فاز باز بعدی را فقط plan کن و قبل از اجرا منتظر تایید بمان:
corevia-market/docs/roadmaps/services/market-module-first-communication-roadmap.fa.md
```

اگر فقط discussion لازم است:

```text
طبق Corevia Standard و roadmap زیر جلو برو، فعلاً فقط decisionهای باز را یکی‌یکی برای بحث آماده کن و هیچ پیاده‌سازی انجام نده:
corevia-market/docs/roadmaps/services/market-module-first-communication-roadmap.fa.md
```

## Run / Usage
- برای شروع هر فاز، ابتدا `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-module-first-communication-roadmap-phase.values.yaml` اجرا شود.
- بعد از تایید انسانی، فقط همان فاز و evidence همان فاز به‌روزرسانی شود.

## Validation / Verification
- `corevia-standards/bin/corevia-run plan --pattern roadmap-phase.execute --values corevia-market/.corevia/operations/market-module-first-communication-roadmap-phase.values.yaml`
- `ruby ../corevia-standards/validators/corevia-standards/validate.rb --target corevia-market --check-repo`

## Troubleshooting
- اگر dependency inventory کامل نیست، refactor اجرایی را شروع نکنید و Phase 1 را باز نگه دارید.
- اگر یک تغییر به publish، deploy، Nexus یا provider production نیاز دارد، آن را از اجرای roadmap جدا و gate مستقل بگیرید.

## Decisions
- `DEC-M001` module-first communication: domain/application فقط به contract/port وابسته باشد.
- `DEC-M002` composition adapter policy: distributed با HTTP/event، ApiExposer با in-process adapter.
- `DEC-M003` event/outbox policy: event برای notification، reconciliation، audit و projection؛ نه جایگزین command flow user-facing.
- `DEC-M004` ApiExposer provider model: providerهای SepidarRest/SepidarDB قابل تعویض باشند.
- `DEC-M005` shared-to-kit migration policy: `shared/*` با `Corevia.Kit.*` جایگزین شود.
- `DEC-M006` orchestration placement: workflow سطح composition باشد؛ سرویس مستقل فقط با decision جدا.

## Phases

### Phase 1 - Dependency Inventory and Coupling Map
Status: Planned

Outcome:
- نقشه دقیق couplingهای فعلی و نوع هر ارتباط آماده review است.

Deliverables:
- dependency map برای service-to-service HTTP، event assembly reference و provider/data access
- دسته‌بندی هر dependency به command، lookup، validation، notification، integration event یا provider access
- debt list برای مواردی که payment roadmap فعلاً موقت نگه می‌دارد

Tasks:
- [ ] ارتباط‌های `Basket -> Catalog/Customer/Order/Payment` استخراج شود.
- [ ] ارتباط‌های `Payment -> Order/Invoice` استخراج شود.
- [ ] ارتباط‌های `Order -> Customer` و `Identity -> OTP` استخراج شود.
- [ ] ارتباط `OTP -> Notification` و notification/SMS providerها استخراج شود.
- [ ] referenceهای integration event و `shared/*` استخراج شود.

Acceptance:
- [ ] هر dependency مالک، مصرف‌کننده، نوع ارتباط و ریسک migration داشته باشد.
- [ ] موارد blocker برای ApiExposer مشخص باشند.

Verification:
- `rg` source review و گزارش dependency map.

Evidence:
- گزارش inventory در docs/specs یا بخش evidence همین roadmap.

### Phase 2 - Architecture Decisions
Status: Planned

Outcome:
- decisionهای معماری برای module-first communication و composition adapterها accepted هستند.

Deliverables:
- decision log برای `DEC-M001` تا `DEC-M006`
- impact map روی payment roadmap و ApiExposer

Tasks:
- [ ] `DEC-M001` تا `DEC-M006` برای بحث آماده شوند.
- [ ] outcome هر decision ثبت شود.
- [ ] تاثیر decisionها روی phaseهای بعدی roadmap ثبت شود.

Acceptance:
- [ ] هیچ refactor اجرایی قبل از accepted شدن decisionهای وابسته شروع نشده باشد.

Verification:
- review decision log و لینک‌های roadmap.

Evidence:
- decision log و updateهای roadmap.

### Phase 3 - Contract Packages
Status: Planned

Outcome:
- bounded contextها contract/portهای versionable دارند و به implementation هم وابسته نیستند.

Deliverables:
- contract package plan برای Customer، Catalog، Order، Invoice، Payment، Basket، OTP و Notification
- DTO و portهای stable برای lookup، validation و command

Tasks:
- [ ] contractهای Customer/Catalog/Order/Invoice تعریف شوند.
- [ ] contractهای Payment/Basket/OTP/Notification تعریف شوند.
- [ ] مرز DTOها از entityهای داخلی جدا شود.
- [ ] versioning و compatibility policy مشخص شود.

Acceptance:
- [ ] consumerها بتوانند فقط contract package را reference کنند.

Verification:
- contract review و build plan.

Evidence:
- spec contract packages.

### Phase 4 - Adapter Split
Status: Planned

Outcome:
- هر port حداقل سیاست adapter distributed و in-process دارد.

Deliverables:
- distributed adapter policy برای HTTP/service auth/service discovery/retry
- in-process adapter policy برای ApiExposer

Tasks:
- [ ] adapterهای HTTP فعلی به distributed adapter map شوند.
- [ ] adapterهای in-process برای ApiExposer طراحی شوند.
- [ ] timeout، retry و error mapping استاندارد شوند.

Acceptance:
- [ ] composition بتواند adapter را انتخاب کند، نه application/domain.

Verification:
- source review و contract tests plan.

Evidence:
- adapter mapping spec.

### Phase 5 - ApiExposer Modular Monolith
Status: Planned

Outcome:
- ApiExposer بتواند Customer، Catalog، Order و Invoice را به شکل modular monolith compose کند.

Deliverables:
- ApiExposer host design
- provider selection contract برای `SepidarRest` و `SepidarDB`

Tasks:
- [ ] module composition model برای ApiExposer تعریف شود.
- [ ] provider abstraction برای accounting/customer data تعریف شود.
- [ ] config-driven provider selection مشخص شود.
- [ ] boundaryهای database و external accounting access ثبت شوند.

Acceptance:
- [ ] ApiExposer برای REST و DB provider بدون تغییر application logic قابل طراحی باشد.

Verification:
- architecture review و provider contract tests plan.

Evidence:
- ApiExposer composition spec.

### Phase 6 - Event and Outbox Standardization
Status: Planned

Outcome:
- eventها coupling implementation ایجاد نمی‌کنند و برای side-effectهای درست استفاده می‌شوند.

Deliverables:
- event contract policy
- distributed outbox و in-process dispatcher policy

Tasks:
- [ ] eventهای فعلی از assemblyهای implementation جدا شوند.
- [ ] RabbitMQ/outbox برای distributed mode تعریف شود.
- [ ] in-process dispatcher/local outbox برای ApiExposer تعریف شود.
- [ ] notification، reconciliation، audit و projection event-driven شوند.

Acceptance:
- [ ] command flow user-facing جایگزین event-only نشده باشد.
- [ ] event contractها مستقل و versionable باشند.

Verification:
- event contract review و test plan.

Evidence:
- event/outbox spec.

### Phase 7 - Shared Removal and Kit Migration
Status: Planned

Outcome:
- dependency به `shared/*` حذف و با `Corevia.Kit.*` packageها جایگزین شده است.

Deliverables:
- migration map از shared packageها به Corevia Kit
- Nexus platform package source policy

Tasks:
- [ ] mapping برای Http، EventBus، Messaging، ServiceDiscovery و ServiceAuth ثبت شود.
- [ ] mapping برای Config، Secrets، Cache، CDC و ErrorHandling ثبت شود.
- [ ] package source Nexus platform و version policy مشخص شود.
- [ ] migration order برای repoهای جدا تعیین شود.

Acceptance:
- [ ] serviceها بدون monorepo shared قابل build باشند.

Verification:
- package reference audit و build plan.

Evidence:
- shared-to-kit migration report.

### Phase 8 - Split-Repo Readiness
Status: Planned

Outcome:
- سرویس‌ها و contract packageها برای repoهای جدا آماده هستند.

Deliverables:
- repo split readiness checklist
- CI/build/package versioning policy

Tasks:
- [ ] build مستقل هر سرویس تعریف شود.
- [ ] follows/repo metadata برای repoهای هدف مشخص شود.
- [ ] contract package release policy ثبت شود.
- [ ] compatibility و deprecation policy ثبت شود.

Acceptance:
- [ ] جداسازی repoها بدون شکستن composition قابل برنامه‌ریزی باشد.

Verification:
- dry-run build/CI plan و metadata review.

Evidence:
- split-readiness report.

## Validation
- values مربوط به `roadmap.create-or-update` پاس شود.
- values مربوط به `roadmap-phase.execute` plan تولید کند.
- همه فایل‌های انسانی جفت فارسی/انگلیسی داشته باشند.
- هیچ secret خامی در roadmap یا decisionها نباشد.

## Update Policy
Allowed:
- اضافه کردن فاز بعد از accepted شدن decision.
- اصلاح لینک، status و evidence.
- شکستن فازها وقتی outcome مستقل دارند.

Requires decision:
- اضافه کردن سرویس orchestration مستقل.
- تغییر policy event-only برای command flow.
- حذف یا bypass کردن contract/portها.
- تغییر provider پیش‌فرض ApiExposer.
- تغییر package source یا Nexus target.

## Metadata
- Last Updated: 2026-06-16
- Status: Draft
- Version: 0.1.0

## Change Log
- 2026-06-16: ایجاد roadmap ماژول‌فرست برای اصلاح ارتباطات و ApiExposer.

## Ownership
Product Engineering
