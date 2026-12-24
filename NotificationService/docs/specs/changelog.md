[فارسی](./changelog.fa.md)

# NotificationService Spec Changelog

## 0.5.5 (2026-07-11)
- Added best-effort push delivery after successful payment SMS using the same template parameters.
- Added configurable wallet and invoice push templates without changing shared Vault/Consul extensions.
- Bumped NotificationService runtime version to `2.0.13`.

## 0.5.6 (2026-07-11)
- Added durable push subscription storage and verified-phone targeting for complementary OTP push.
- Bumped NotificationService runtime version to `2.0.14`.

## 0.5.4 (2026-06-30)
- Added default Farapayamak template mappings for payment post-processing SMS: `PaymentWalletReceiptRegistered` -> `206405` and `PaymentInvoiceRegistered` -> `180507`.
- Documented that PaymentService sends receipt SMS only for wallet top-up and invoice SMS only for online checkout.
- Synchronized NotificationService versioning to `2.0.12` for this runtime notification contract change.

## 0.5.3 (2026-04-22)
- Restored a valid baseline `appsettings.json` contract for `NotificationService.Api` so runtime startup no longer fails on an empty config file.
- Synchronized NotificationService versioning to `2.0.8` for this runtime recovery change.

## 0.5.2 (2026-04-13)
- Added fail-fast push bootstrap validation through `AddPushNotificationExtensionWithValidation(...)` so missing `VAPID_*` secrets stop startup instead of failing later at request time.
- Added NotificationService runtime migration checklist documentation with local audit/classification evidence and an explicit blocked state for external Consul/Vault/discovery verification when runtime access is unavailable.
- Synchronized NotificationService versioning to `2.0.7` for this runtime behavior change.

## 0.5.0 (2026-04-08)
- Added centralized runtime bootstrap extension to merge Consul and Vault values into IConfiguration before option binding.
- Expanded runtime contract with explicit `CONFIG_CENTER_PREFIX` and `SECRET_STORE_PATH` paths.
- Standardized extension naming to `ConfigLoaderExtension` and documented kebab-case to .NET key mapping.

## 0.4.0 (2026-04-07)
- Added startup wiring for `ConfigCenterExtension` and `SecretStoreExtension`.
- Documented centralized config and secrets provider contracts in service specs.


## 0.3.0 (2026-02-17)
- Replaced generic baseline with service-logic aware spec content.
- Added explicit responsibility/dependency/negative-scenario contract notes.

## 0.2.0 (2026-02-17)
- Completed service-level baseline specs (`overview`, `contracts`, `acceptance`).

## 0.1.0
- Initial service-level spec baseline.
