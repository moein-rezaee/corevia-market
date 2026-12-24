[English](./identity-mcp-ci-validation.md) | [فارسی](./identity-mcp-ci-validation.fa.md)

# اعتبارسنجی CI برای MCP سرویس Identity

وضعیت: فعال

## Purpose

اولین مهاجرت واقعی Runtime به MCP متعلق به IdentityService است. اعتبارسنجی Merge Request آن عمداً از انتشار Image، Deploy، Mutation گیت‌وی و Rollout مشتری جدا نگه داشته می‌شود.

## Scope

این قرارداد Gate هدفمند Merge Request برای اولین مهاجرت واقعی Runtime به MCP در IdentityService را پوشش می‌دهد. انتشار Image، Deploy، Mutation گیت‌وی، Integration مربوط به AD/LDAP یا Keycloak و Rollout مشتری خارج از این scope است.

## Prerequisites

- گروه Canonical مربوط به NuGet در Nexus برای Runner در دسترس باشد.
- Branch شامل Manifest MCP و پروژه تست `IdentityService.Mcp` باشد.

## Configuration

این Job از Image `nexus.example.invalid:8083/dotnet/sdk:9.0` استفاده می‌کند و از طریق `.ci/create-nuget-config.sh` یک تنظیمات NuGet محلی برای همان Job می‌سازد. Job با تغییر Runtime MCP و Application، زیرساخت، Bootstrap مشترک، Solution یا قرارداد CI مستقیم آن اجرا می‌شود.

Gate مکمل Standard از Image نسخه‌دار داخلی `nexus.example.invalid:8083/corevia/bootstrap-installer-ci:1.0.0` استفاده می‌کند. این Image Ruby، Git، گواهی‌های CA و .NET SDK را تأمین می‌کند و به Image عمومی mirrorنشده‌ی `ruby:*` یا نصب Runtime با APT/اینترنت در زمان Pipeline وابسته نیست. Checkout نسخه pin‌شده Standards از مسیر HTTP داخلی GitLab پلتفرم (`http://192.0.2.2:8088`) و با GitLab Job Token انجام می‌شود؛ Runner برای این Checkout از Hostname عمومی GitLab استفاده نمی‌کند.

## Run / Usage

Job با نام `validate:identity-mcp-runtime` زمانی اجرا می‌شود که Runtime مربوط به MCP Identity یا Application، زیرساخت، Bootstrap مشترک، Solution یا قرارداد CI مستقیم آن تغییر کند. این Job موارد زیر را انجام می‌دهد:

- Restore پروژه تست MCP از گروه Canonical مربوط به NuGet در Nexus؛
- Build پروژه `IdentityService.Mcp` در حالت Release؛
- اجرای Suite تست MCP؛
- نمایش مرز Reference پروژه و شکست‌دادن Job در صورت Reference به `IdentityService.Api`؛
- شکست‌دادن Job در صورت دسترسی Source MCP به Controller، HTTP Client، Entity Framework، Repository، SQL یا Data Access مستقیم.

این Job نباید Image منتشر کند، سرویس را Deploy کند، گیت‌وی را تغییر دهد یا Rollout مشتری انجام دهد.

Job مکمل `validate:identity-mcp-standard` از Checkout نسخه pin‌شده Corevia Standards استفاده می‌کند و Validatorهای Facade سرویس، Contract MCP، برابری API/MCP، ایجاد Source و مهاجرت Source را از طریق `.ci/validate-identity-mcp-contract.sh` و به‌صورت صریح با Bash اجرا می‌کند. اگر Permission جدید Authorization API Mapping متناظر نداشته باشد، Tool یتیم/غیرقابل‌استفاده باشد، محدودیت‌ها Drift کنند یا عملیات پروتکلی ممنوع Expose شود، این Gate Fail-closed می‌شود. Grantهای API و MCP عمداً جدا هستند.

## Validation / Verification

Gate Runtime پروژه تست MCP را Restore می‌کند، `IdentityService.Mcp` را در حالت Release Build می‌کند، Suite تست MCP را اجرا می‌کند، مرز Reference پروژه را نمایش می‌دهد و در صورت Reference به `IdentityService.Api` یا دسترسی Source MCP به Controller، HTTP Client، Entity Framework، Repository، SQL یا Data Access مستقیم شکست می‌خورد. Gate استاندارد نیز Catalog ۴۱تایی، ۳۶ Tool فعال، پنج Binding غیرقابل‌Expose عملیات پروتکلی، Pattern چرخه عمر و قواعد Fail-closed برابری را مستقل بررسی می‌کند.

معادل محلی آن:

```text
dotnet test IdentityService/IdentityService.Mcp.Tests/IdentityService.Mcp.Tests.csproj --configuration Release
```

## قرارداد معماری

`IdentityService.Mcp` یک Sibling Adapter است. Toolها مستقیماً Use Caseهای Identity در Application/MediatR را فراخوانی می‌کنند و Manifest MCP، Execution Context تحت مالکیت سرور، مجوزهای Self/Admin/Delegated، مرز Tenant، Approval، Audit، Redaction و قواعد Transport استاندارد Corevia را enforce می‌کنند.

## Troubleshooting

اگر Job در Restore شکست خورد، اتصال Runner به Nexus و تنظیمات NuGet محلی Job را بررسی کنید. اگر Boundary Check شکست خورد، Dependency را پشت Application/MediatR مربوط به Identity قرار دهید؛ MCP نباید از API/Controller عبور کند یا Data Access مستقیم داشته باشد.

## Change Log

- 2026-08-29: ثبت Gate هدفمند CI برای Runtime MCP Identity و قرارداد حاکمیت سطح مخزن.
- 2026-08-29: Job اعتبارسنجی Standard به Image نسخه‌دار داخلی Corevia منتقل شد، چون مسیر Image عمومی `ruby:*` در Registry پلتفرم منتشر نشده است.
- 2026-08-29: Checkout نسخه pin‌شده Standards به مسیر HTTP داخلی GitLab پلتفرم (`192.0.2.2:8088`) و GitLab Job Token منتقل شد، چون Runner نمی‌تواند برای این Checkout از Hostname عمومی GitLab استفاده کند.
- 2026-08-29: Validator استاندارد به‌صورت صریح با Bash اجرا می‌شود، چون قرارداد آن از `pipefail` استفاده می‌کند و با `sh` سازگار نیست.

## Ownership

چون Workflow مربوط به حاکمیت سطح مخزن است، این Spec و نسخه `package.json` ریشه باید همراه Workflow به‌روزرسانی شوند. نسخه Release Runtime Identity همچنان توسط Sourceهای نسخه خود Identity مدیریت می‌شود.

تیم IdentityService مالک پیاده‌سازی MCP و Gate هدفمند است. Platform Engineering مالک Runner، Nexus و Findingهای Baseline کل مخزن است. تست‌های محلی و CI هدفمند پیاده‌سازی MCP Identity را اثبات می‌کنند و Mutationهای بیرونی به Evidence و Approval مستقل نیاز دارند.
