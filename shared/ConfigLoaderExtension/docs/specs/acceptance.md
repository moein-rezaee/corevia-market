[فارسی](./acceptance.fa.md)

# ConfigLoaderExtension Acceptance Spec

## Scenario 1: Merge Config
- Given centralized config keys under the configured prefix
- When bootstrap extension runs
- Then .NET section keys are available in IConfiguration

## Scenario 1C: Required Bootstrap Paths
- Given `CONFIG_CENTER_PREFIX` or `SECRET_STORE_PATH` is missing or empty
- When bootstrap extension runs
- Then startup fails with a clear non-secret error identifying the missing bootstrap key

## Scenario 1D: Service-Scoped Consul Prefix
- Given `CONFIG_CENTER_PREFIX` points to a service-scoped Consul prefix
- When bootstrap extension reads centralized config
- Then ConfigCenter is queried with that prefix
- And returned keys are mapped relative to that prefix without requiring a hardcoded service path

## Scenario 1A: Native Service Env Loading
- Given a native installed service starts with a working directory that is not the published application directory
- And the working directory contains an `.env` file that does not define `SECRET_STORE_PATH`
- And `.env` exists beside the published executable
- When `RuntimeEnvironmentFileLoader.Load()` runs before `WebApplicationBuilder` creation
- Then bootstrap keys such as `VAULT_ADDR`, `VAULT_TOKEN`, and `SECRET_STORE_PATH` are available to `IConfiguration`
- And Vault secrets such as `JWT_SECRET` can be merged before JWT registration

## Scenario 1B: Publish Includes Env File
- Given an API project has a service-local `.env`
- When the API project is published for a native installer package
- Then the publish output contains `.env` beside the executable
- And the installed service can load Vault bootstrap values without relying on the service manager working directory

## Scenario 2: Kebab-Case Mapping
- Given a Consul relative key path such as `notification-sms/templates/otp`
- When bootstrap extension maps keys
- Then IConfiguration contains `NotificationSms:Templates:Otp`

## Scenario 3: Merge Secrets
- Given a valid secret path in Vault
- And local `.env` contains an empty placeholder for the same key
- When bootstrap extension runs
- Then env-style secret keys are available in IConfiguration
- And the empty local placeholder does not override the centralized secret value

## Scenario 3B: Centralized Value Precedence
- Given `ORDER_BASE_URL` exists in both the service Vault path and local compatibility `.env`
- When Vault loading succeeds
- Then the Vault value is the final `IConfiguration["ORDER_BASE_URL"]` value
- And the local value is used only if the centralized key cannot be loaded

## Scenario 4: Fallback
- Given Consul/Vault is unavailable
- When bootstrap extension runs
- Then local appsettings/environment values remain usable
- And warning/error logs explicitly indicate fallback activation without exposing secret values

## Scenario 5: Standalone Bootstrap Omitted
- Given `CONFIG_CENTER_PREFIX` or `SECRET_STORE_PATH` is omitted for standalone launch
- When bootstrap extension runs
- Then the missing provider path is skipped
- And no cross-service default prefix or secret path is used

## Scenario 4A: Provider Cache Recovery
- Given the installer has seeded a complete snapshot at `COREVIA_RUNTIME_CACHE_PATH`
- When Consul or Vault is unavailable during service startup
- Then the last local snapshot supplies the missing centralized values
- And a failed or partial provider read does not overwrite the snapshot

## Scenario 4B: Five-Minute Refresh
- Given both providers become reachable after startup
- When the hosted refresh interval elapses
- Then the complete local snapshot is atomically replaced with current Consul and Vault values
- And refresh failure retains the previous snapshot

## Last Updated
- 2026-08-05
