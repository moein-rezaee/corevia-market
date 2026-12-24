[فارسی](./changelog.fa.md)

# OTPService Spec Changelog

## 0.4.5 (2026-09-03)
- Decoupled OTP API response time from slow SMS provider calls with a bounded in-process notification queue and four delivery workers.
- Added explicit queue-backpressure handling that removes stale OTP state when notification acceptance fails.
- Added provider-timeout observability and bumped OTPService runtime version to `2.0.13`.

## 0.4.4 (2026-07-11)
- OTP SMS requests now pass the verified phone as a best-effort push target.
- Bumped OTPService runtime version to `2.0.10`.

## 0.4.3 (2026-04-13)
- Removed dead local `OTP_DISCOVERY_*` environment keys; discovery registration metadata stays in Consul operational state only.
- Added an explicit API project reference to `ServiceDiscoveryExtension`.
- Refreshed runtime migration evidence with real server reads for Consul, Vault, and Swagger, normalized OTP Consul discovery naming to `nikplus-prd-online-shop-otp-service-5254`, and added `ServiceDiscovery:Services:Notification` consumer keys to Consul.


## 0.4.2 (2026-04-09)
- Completed centralized migration of `Swagger:*` runtime config to Consul (with appsettings defaults retained).
- Updated contracts/overview classification to include Swagger centralized keys and verification endpoint.


## 0.4.1 (2026-04-09)
- Completed centralized runtime provisioning for OTP (`Consul` config, `Vault` secrets, `Consul` discovery registration).
- Added checklist validation evidence and discovery health verification notes.
- Added explicit execution-order contract: cleanup -> centralized provisioning/verification -> CI/CD changes.


## 0.4.0 (2026-04-09)
- Migrated specs to runtime migration template structure (`overview`, `contracts`, `acceptance`).
- Added explicit Consul/Vault/ConfigLoader bootstrap contracts.
- Added discovery validation and checklist-based acceptance gates.
- Added local cleanup and runtime bootstrap variable governance.

## 0.3.0 (2026-02-17)
- Replaced generic baseline with service-logic aware spec content.
- Added explicit responsibility/dependency/negative-scenario contract notes.

## 0.2.0 (2026-02-17)
- Completed service-level baseline specs (`overview`, `contracts`, `acceptance`).

## 0.1.0
- Initial service-level spec baseline.
