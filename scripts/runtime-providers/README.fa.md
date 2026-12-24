[English](./README.md)

# اعتبارسنجی Runtime Provider

این دایرکتوری runner محلی قرارداد Corevia runtime provider را نگه می‌دارد.
منبع canonical قانون و پیاده‌سازی در `corevia-standards/bin/corevia-runtime` و
`corevia-standards/patterns/runtime-provider-contract.validate/` است.

در repo مارکت فقط manifest سرویس‌ها در `.corevia/runtime-providers.yaml` نگهداری می‌شود تا بعد از
جدا شدن repo سرویس‌ها همین قرارداد بدون drift قابل اجرا باشد.

اجرا:

```sh
scripts/runtime-providers/corevia-runtime validate --manifest .corevia/runtime-providers.yaml --repo-root .
```

برای readback واقعی Consul/Vault، متغیرهای `CONSUL_HTTP_ADDR`، `CONSUL_HTTP_TOKEN`، `VAULT_ADDR` و
`VAULT_TOKEN` را بدهید و `--live` را اضافه کنید.
