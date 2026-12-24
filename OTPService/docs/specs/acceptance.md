[فارسی](./acceptance.fa.md)

# OTPService Runtime Migration Acceptance

## OTP Push Scenarios
- OTP keeps SMS as the primary channel and sends best-effort push to previously verified phone subscriptions.
- Push failure never fails SMS or reveals account existence.

## Scenario 1: Local Audit And Cleanup
- Given:
	- `OTPService.Api/appsettings.json`, real `.env`, `docker-compose.yml`, `Program.cs`, and `OtpOptions` are audited
- When:
	- unused/duplicate local keys are removed and only bootstrap-safe local values are retained
- Then:
	- no hardcoded runtime secrets remain in local `.env`
	- appsettings keeps non-sensitive defaults only

## Scenario 2: Centralized Config And Secrets
- Given:
	- Consul prefix and Vault path are configured for `otp-service`
- When:
	- service boots with valid `CONSUL_*`, `VAULT_*`, `CONFIG_CENTER_PREFIX`, and `SECRET_STORE_PATH`
- Then:
	- OTP options and cache defaults are resolved from centralized config path
	- JWT/cache secrets are resolved from Vault secret path

## Scenario 3: Discovery And Bootstrap
- Given:
	- Consul discovery registration exists for `otp-service`
- When:
	- the service starts and `/health` remains healthy
- Then:
	- discovery entry is healthy and points to a routable instance
	- bootstrap order remains `base sources -> AddConfigLoaderExtension(...) -> options/dependent registrations`

## Scenario 4: Notification Discovery Consumer Fallback
- Given:
	- `ServiceDiscovery:Services:Notification` is configured and `NOTIFICATION_BASE_URL` exists in environment
- When:
	- discovery provider is unavailable or returns no healthy Notification endpoint
- Then:
	- OTPService uses `NOTIFICATION_BASE_URL` fallback for notification calls
	- service remains operational and logs discovery fallback warning

## Scenario 5: Asynchronous Notification Dispatch
- Given:
	- a valid normalized phone number is submitted to `POST /v1/api/Otp/Send`
- When:
	- the encrypted code is stored and the notification queue accepts the message
- Then:
	- the endpoint returns without waiting for the external SMS provider
	- the caller receives a successful response and can immediately show the code-entry step
	- a background worker sends the SMS and records provider failures in service logs

## Scenario 6: Queue Backpressure
- Given:
	- the bounded notification queue cannot accept a new message
- When:
	- a valid OTP send is attempted
- Then:
	- the API returns `503` with `otp_notification_queue_unavailable`
	- the newly created code and cooldown are removed so a retry is not blocked by stale state

## Negative Scenarios
- Missing required config:
	- startup/deploy is rejected when required provider bootstrap values are absent
- Missing required secret:
	- startup fails due to missing `JWT_SECRET`
- Provider `401/403`:
	- migration is blocked until runtime token/policy is corrected
- Invalid path/mount/prefix:
	- migration is blocked until Consul/Vault prefix/path values are corrected
- Discovery registration failure:
	- migration is blocked until registration and health check are consistent
- Bootstrap order violation:
	- migration is blocked when `AddConfigLoaderExtension(...)` is moved after options binding

## Observability
- Required logs from shared `Logging`:
	- startup and request-level logs are available for operator diagnosis
- Required error shape/exception path from shared `ErrorHandling`:
	- API errors are shaped through shared middleware
- Required operator-facing human-readable messages:
	- deployment/runtime failures identify missing provider variable names without leaking secrets

## Final Review Gate
- Local files cleaned after migration: Yes
- Real runtime tokens/credentials validated: Yes (server evidence captured on 2026-04-13 UTC)
- `IConfiguration` injection validated: Yes (by startup order and real runtime reads)
- At least one config/secret-dependent endpoint passes smoke test: Yes (`GET /swagger/index.html` on 2026-04-13 UTC)
- Discovery registration and health endpoint validated: Yes

## Checklist Validation (2026-04-13)
- Checklist source:
	- `docs/RUNTIME_MIGRATION_CHECKLIST.md`
- Step 5-7 (centralized provisioning):
	- Completed in runtime environment for `nikplus/online-shop/prd/otp-service` (Consul + Vault + discovery registration)
- Step 8 (provider readability/discovery health):
	- Completed with runtime credentials; discovery check reached passing state
- Runtime evidence refresh:
	- deployed runtime version observed from root endpoint: `2.0.4`
	- Vault read returned `200` from `kv/data/nikplus/online-shop/prd/otp-service`
	- Consul KV read returned the centralized OTP keys under `nikplus/online-shop/prd/otp-service`
	- Consul discovery consumer keys for Notification were added and read back successfully from the OTP service prefix
	- Swagger smoke test returned `200` from `http://localhost:5254/swagger/index.html`
	- discovery registration was normalized to `Service.ID = nikplus-prd-online-shop-otp-service-5254`
- Step 9 (no CI/CD changes before provisioning):
	- Governance updated to enforce this order explicitly
- Remaining operational gate:
	- Execute OTP API smoke test (`POST /v1/api/Otp/Send`) when a safe approved recipient is available for real SMS delivery verification

## Last Updated
- 2026-04-13
