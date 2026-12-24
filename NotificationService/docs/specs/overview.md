[فارسی](./overview.fa.md)

# NotificationService Overview Spec


## Scope
- Service: `NotificationService`
- Default port: `5260`
- API prefix: `v1/api`

## Responsibilities
- SMS dispatch
- Push notification dispatch
- Provider abstraction/fallback

## Key Dependencies
- SmsProvider
- Push stack
- Gateway
- ConfigCenterExtension (Consul-backed config provider)
- SecretStoreExtension (Vault-backed secret provider)
- ConfigLoaderExtension (centralized configuration bootstrap)

## Architecture Rule
- Keep handler-centric CQRS and Vertical Slice boundaries.
- Keep Domain/Application/Infrastructure separation clean.
- Push bootstrap must fail fast when required `VAPID_*` secrets are missing after centralized/local configuration merge.

## Last Updated
- 2026-04-13

## SMS-to-Push Contract
- A successful payment SMS may trigger a best-effort push when `PushUserId` is supplied.
- Push templates use the same SMS parameters to render the message body.
- Push failure or an absent subscription never changes SMS success.
- VAPID keys remain Vault/Environment inputs; shared configuration extensions are unchanged.
