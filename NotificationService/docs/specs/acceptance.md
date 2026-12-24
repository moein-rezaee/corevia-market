[فارسی](./acceptance.fa.md)

# NotificationService Acceptance Spec


## Positive Scenarios
- Core read scenarios return expected payload and status.
- Core write scenarios persist and return expected success status.

## Negative Scenarios
- Blocked/invalid phone returns deterministic 400
- Provider timeout maps to stable error contract
- Missing `VAPID_SUBJECT`, `VAPID_PUBLIC_KEY`, or `VAPID_PRIVATE_KEY` stops startup with a clear configuration exception.

## Operational Scenarios
- Service starts with expected env and compose configuration.
- Health endpoint stays stable under normal load.
- `ConfigLoaderExtension` still runs before option binding and before JWT/SMS/push registrations.
- Startup must not fail because `NotificationService.Api/appsettings.json` is empty or invalid JSON.
- Runtime migration checklist records local audit results and explicitly marks external Consul/Vault/discovery verification as blocked when runtime access is unavailable.

## Last Updated
- 2026-04-22

## SMS-to-Push Scenarios
- Successful SMS with `pushUserId` sends the configured push with rendered parameters.
- No active subscription or a push provider failure still returns SMS success.
- Wallet and invoice payment SMS use templates `206405` and `180507`.
- OTP SMS remains successful when no verified push subscription exists; when one exists, the OTP is delivered as best-effort push without exposing account existence.
- Restarting NotificationService preserves subscriptions when `PUSH_SUBSCRIPTIONS_DB_PATH` points to persistent storage.
