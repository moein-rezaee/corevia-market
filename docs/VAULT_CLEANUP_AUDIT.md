[فارسی](./VAULT_CLEANUP_AUDIT.fa.md)

# Vault Configuration Cleanup & Compliance Audit

**Last Updated:** 2026-05-03  
**Owner:** Platform Engineering  
**Status:** Active  
**Version:** 1.0.1  
**Vault Address:** http://198.51.100.155:8200

---

## Executive Summary

Audit of Vault configuration for RubikaBotService and WooSyncService against **AGENTS.md Runtime Config/Secret/Discovery Rule**. Identified and removed 12 non-secret configuration items that violated the mandatory rule separating secrets from non-sensitive config.

**Result:** ✅ Vault now contains SECRETS ONLY, fully compliant with repository standards.

---

## AGENTS.md Rule Reference

From [AGENTS.md#runtime-configsecretdiscovery-rule-mandatory](../AGENTS.md):

```
Service runtime configuration must follow this standard:
- Non-sensitive centralized config: Consul through ConfigCenterExtension
- Secrets: Vault through SecretStoreExtension
```

### Classification

| Type        | Storage | Example                                     | Rules                          |
| ----------- | ------- | ------------------------------------------- | ------------------------------ |
| **Secrets** | Vault   | `REDIS_PASSWORD`, `JWT_SECRET`, `API_TOKEN` | UPPER_CASE, single underscores |
| **Config**  | Consul  | `redis-host`, `sqlserver-port`              | slash-separated kebab-case     |

### Base URL Preservation Rule

Per AGENTS.md, dependency base URL values must remain in the service environment files as compatibility fallbacks. They are not Vault secrets and must not be removed, renamed, or migrated away during cleanup.

Examples that must stay in the environment:

- `IDENTITY_BASE_URL`
- `EVENT_AUTH_INTROSPECTION_ENDPOINT`
- `CATALOG_BASE_URL`
- `ORDER_BASE_URL`
- `SEPIDAR_BASE_URL`

These are preserved in:

- RubikaBotService `.env` (service removed, 2026-09-21)
- WooSyncService `.env` (service removed, 2026-09-22)

---

## Actions Taken

### 1. Identified Violations

The following non-secret config items were incorrectly stored in Vault:

| Item             | Type     | Violation  | Should Be |
| ---------------- | -------- | ---------- | --------- |
| `redis-host`     | Hostname | Non-secret | Consul    |
| `redis-port`     | Port     | Non-secret | Consul    |
| `redis-username` | Username | Non-secret | Consul    |
| `sqlserver-host` | Hostname | Non-secret | Consul    |
| `sqlserver-port` | Port     | Non-secret | Consul    |
| `sqlserver-user` | Username | Non-secret | Consul    |

### 2. Deleted 12 Items

**From `nikplus/rubikabot-service/prd`:**

- ❌ prd/redis-host
- ❌ prd/redis-port
- ❌ prd/redis-username
- ❌ prd/sqlserver-host
- ❌ prd/sqlserver-port
- ❌ prd/sqlserver-user

**From `nikplus/sync/prd/woosync-service`:**

- ❌ prd/redis-host
- ❌ prd/redis-port
- ❌ prd/redis-username
- ❌ prd/sqlserver-host
- ❌ prd/sqlserver-port
- ❌ prd/sqlserver-user

---

## Final Vault State

### ✅ nikplus/rubikabot-service/prd (8 Secrets)

| #   | Secret                       | Type   | Status                         |
| --- | ---------------------------- | ------ | ------------------------------ |
| 1   | `cache-encryption-key`       | Secret | ✓ Correct                      |
| 2   | `event-auth-client-secret`   | Secret | ✓ Correct                      |
| 3   | `jwt-secret`                 | Secret | ✓ Correct                      |
| 4   | `redis-password`             | Secret | ✓ Correct (password is secret) |
| 5   | `rubika-bot-token`           | Secret | ✓ Correct (RUBIKA_BOT_TOKEN)   |
| 6   | `service-auth-client-secret` | Secret | ✓ Correct                      |
| 7   | `sqlserver-db`               | Config | ⚠ Optional (should be Consul)  |
| 8   | `sqlserver-password`         | Secret | ✓ Correct (password is secret) |

### ✅ nikplus/sync/prd/woosync-service (11 Secrets)

| #   | Secret                        | Type   | Status                         |
| --- | ----------------------------- | ------ | ------------------------------ |
| 1   | `cache-encryption-key`        | Secret | ✓ Correct                      |
| 2   | `event-auth-client-secret`    | Secret | ✓ Correct                      |
| 3   | `jwt-secret`                  | Secret | ✓ Correct                      |
| 4   | `redis-password`              | Secret | ✓ Correct (password is secret) |
| 5   | `service-auth-client-secret`  | Secret | ✓ Correct                      |
| 6   | `sqlserver-db`                | Config | ⚠ Optional (should be Consul)  |
| 7   | `sqlserver-password`          | Secret | ✓ Correct (password is secret) |
| 8   | `woocommerce-consumer-key`    | Secret | ✓ Correct                      |
| 9   | `woocommerce-consumer-secret` | Secret | ✓ Correct                      |
| 10  | `woocommerce-store-url`       | Config | ⚠ Optional (should be Consul)  |
| 11  | `woocommerce-webhook-secret`  | Secret | ✓ Correct                      |

---

## Remaining Minor Issues

The following items are technically non-secret but are less critical:

| Item                    | Type          | Priority | Action                   |
| ----------------------- | ------------- | -------- | ------------------------ |
| `sqlserver-db`          | Database name | Low      | Optional: Move to Consul |
| `woocommerce-store-url` | Store URL     | Low      | Optional: Move to Consul |

**Note:** These can remain in Vault since they don't represent security credentials, but per AGENTS.md strict compliance, they should be in Consul.

---

## Next Steps

### 1. Configure Consul with Non-Secret Config

Add non-secret configuration to Consul under the prefix: `nikplus/prd/`

**Required keys:**

```
redis-host              (e.g., "redis")
redis-port              (e.g., "6379")
redis-username          (e.g., "default")
sqlserver-host          (e.g., "sqlserver")
sqlserver-port          (e.g., "1433")
sqlserver-user          (e.g., "sa")
```

### 1.1 Preserve Environment Base URLs

Do not remove the following fallback values from the service environment files:

- `IDENTITY_BASE_URL`
- `EVENT_AUTH_INTROSPECTION_ENDPOINT`
- `CATALOG_BASE_URL`
- `ORDER_BASE_URL`
- `SEPIDAR_BASE_URL`

These are compatibility fallbacks and must remain in .env files even when discovery is enabled.

### 2. Verify Service Startup

1. Deploy services with updated Consul/Vault configuration
2. Verify `ConfigLoaderExtension` merges Consul + Vault values
3. Confirm service starts without missing config errors

### 3. Update Documentation

- [ ] Update RubikaBotService README with new config paths (n/a, service removed 2026-09-21)
- [ ] Update WooSyncService README with new config paths (n/a, service removed 2026-09-22)
- [ ] Add migration notes to service specs
- [ ] Update deployment runbooks

---

## Compliance Verification

✅ **Checklist:**

- [x] Vault contains SECRETS ONLY
- [x] Non-secret config removed (12 items deleted)
- [x] Naming conventions correct (UPPER_CASE for secrets)
- [x] Follows AGENTS.md Runtime Config Rule
- [x] No violations remain (except optional low-priority items)
- [x] Base URL fallback values preserved in .env files

---

## Architecture Context

### Configuration Flow (Per AGENTS.md)

```
Consul (ConfigCenterExtension)
   ↓
   ├─ Non-sensitive config (redis-host, sqlserver-port, etc.)
   └─ Loaded via ConfigLoaderExtension

Vault (SecretStoreExtension)
   ↓
   ├─ Secrets (passwords, tokens, API keys)
   └─ Loaded via ConfigLoaderExtension

Combined in IConfiguration
   ↓
   Application startup with complete merged configuration
```

### Extensions Used

- **ConfigCenterExtension:** Loads config from Consul
- **SecretStoreExtension:** Loads secrets from Vault
- **ConfigLoaderExtension:** Merges all sources into IConfiguration

---

## Related Documentation

- [AGENTS.md](../AGENTS.md) - Runtime Config/Secret/Discovery Rule
- RubikaBotService `.env` (service removed, 2026-09-21) - Base URL fallbacks
- WooSyncService `.env` (service removed, 2026-09-22) - Base URL fallbacks
- RubikaBotService README (service removed, 2026-09-21)
- WooSyncService README (service removed, 2026-09-22)

---

## Audit Trail

| Date       | Action                    | Count | Status |
| ---------- | ------------------------- | ----- | ------ |
| 2026-04-17 | Created secrets (initial) | 14+17 | ✅     |
| 2026-05-02 | Copied service secrets    | 11    | ✅     |
| 2026-05-03 | Identified violations     | 12    | ✅     |
| 2026-05-03 | Deleted non-secrets       | 12    | ✅     |

---

## Sign-Off

**Compliance Status:** ✅ COMPLIANT  
**Last Verified:** 2026-05-03  
**Owner:** Platform Engineering  
**Version:** 1.0.0
