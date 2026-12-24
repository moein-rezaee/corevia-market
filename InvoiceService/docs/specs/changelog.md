[فارسی](./changelog.fa.md)

# InvoiceService Spec Changelog

## 0.4.39 (2026-10-21)

- Fixed the receipt header ledger for POS receipts created by the SepidarDB approved-invoice flow. `EnsureReceiptVoucherAsync` set `RPA.ReceiptHeader.AccountSlRef` to the POS deposit ledger (107, card-reader balance) while the voucher credits the receivable ledger (117, trade receivables); when the customer re-issued or aggregated vouchers from the receipts, the credit side landed on the card-reader balance. The header now carries the receivable ledger, matching the corrected 15 Mehr 1405 Samendaro receipts and the quotation flow's rule that the header ledger equals the voucher's credit-side ledger. Debit (POS ledger and POS detailed account) and credit (customer detailed account) rows are unchanged. Existing documents are not rewritten.
- Bumped InvoiceService runtime version metadata to `1.0.128`.

## 0.4.38 (2026-10-20)

- Fixed `GET /v1/api/Receipt/ByQuotation/{quotationId}` returning 403 for Corevia Sync (258 occurrences on ItPaj, still failing after the `invoices.read` scope was granted to the `woosync-service` Identity client). `ReceiptController` carried a class-level `[Authorize(Policy = "InvoiceWriteAccess")]` and the action added `[Authorize(Policy = "InvoiceReadAccess")]`; ASP.NET Core requires every `[Authorize]` attribute, so the read-only status check also demanded a write scope that Sync does not have. The write policy now sits on the two `POST` actions (`BasedOnInvoice` and the standalone receipt) and the `GET` requires only the read policy. Access to the write endpoints is unchanged.
- Bumped InvoiceService runtime version metadata to `1.0.127`. Local build is not possible on the authoring workstation (Nexus restore returns 401); build and tests run in the pipeline.

## 0.4.37 (2026-10-20)

- Added the opt-in `QuotationReceiptFlow:SkipUnmappedGateways` (Consul `quotation-receipt-flow/skip-unmapped-gateways`, default `false`). When true, a paid Woo quotation whose gateway token has no entry in `QuotationReceiptFlow:Gateways` is skipped with an information log instead of throwing; previously the throw made the event consumer retry the same event indefinitely (hundreds of error lines per minute for ItPaj's TorobPay orders). A gateway that is configured with invalid account references still fails, and the default keeps the fail-closed behavior for other customers. ItPaj enables it so only its mapped SEP/Saman gateway gets a receipt.
- Added `WooQuotationReceiptHandlerTests` coverage for the skip behavior and the key to `appsettings.example.json`.
- Bumped InvoiceService runtime version metadata to `1.0.126`. Local build is not possible on the authoring workstation (Nexus restore returns 401); build and tests run in the pipeline.

## 0.4.36 (2026-10-19)

- Fixed quotation-based receipt creation failing with `Invalid column name 'AdditionFactorInBaseCurrencyVatEffective'` (and the other `AdditionFactor*` and `CustomerRealNameEn` names) on SepidarDB. The `QuotationSnapshot` entity is read directly in `SepidarDbReceiptRepository.CreateBasedOnQuotationAsync`, but its property names differ from the real `SLS.Quotation` columns; the column names are now mapped explicitly (`AdditionFactor_VatEffective`, `AdditionFactorInBaseCurrency_VatEffective`, `AdditionFactor_VatIneffective`, `AdditionFactorInBaseCurrency_VatIneffective`, `CustomerRealName_En`). The raw SQL in `SepidarDbInvoiceRepository.LoadQuotationAsync` no longer aliases those columns.
- Bumped InvoiceService runtime version metadata to `1.0.125`. Local build is not possible on the authoring workstation (Nexus restore returns 401); build and tests run in the pipeline.

## 0.4.35 (2026-10-13)

- Fixed Sepidar document numbering so invoice, receipt, settlement, and voucher business numbers are independent of primary-key IDs. Voucher `Number`/`ReferenceNumber` use the fiscal-year sequence and `DailyNumber` uses the normalized business date; existing documents are not renumbered.
- Bumped InvoiceService runtime version metadata to `1.0.124`.

## 0.4.34 (2026-10-08)

- Added an opt-in, idempotent SepidarDB invoice-remainder settlement stage after an approved invoice receipt. The header and both settlement items use `FMK.spGetNextId` for their own primary keys; the business `Number` remains separate.
- Bumped InvoiceService runtime version metadata to `1.0.123`.

## 0.4.33 (2026-10-07)

- Woo quotation receipt markers now support percent-encoded gateway and
  transaction values; the handler decodes them before gateway mapping and
  persisting the original transaction ID as the receipt tracking code. The
  flow remains opt-in and unmapped gateways still fail closed.
- Bumped InvoiceService runtime version metadata to `1.0.122`.

## 0.4.32 (2026-10-04)

- Woo quotation receipt processing now requires an explicit persisted payment marker and valid gateway mapping, and can require a gateway transaction ID before recording a receipt. When present, the transaction ID is stored as the Sepidar POS receipt tracking code. The flow remains disabled by default.
- Bumped InvoiceService runtime version metadata to `1.0.121`.

## 0.4.31 (2026-10-02)

- Normalized every business-date value InvoiceService writes through `SepidarDB` for invoices, receipts/drafts/POS rows, and receipt/invoice voucher headers to calendar-day precision. `CreationDate` and `LastModificationDate` remain actual write timestamps.
- Bumped InvoiceService runtime version metadata to `1.0.120`.

## 0.4.30 (2026-10-02)

- `QuotationReceiptFlow`'s payment-registration representation (`RPA.ReceiptPos` vs `RPA.ReceiptDraft`) is now config-driven, Consul-first, and non-hardcoded: `QuotationReceiptFlowOptions.DefaultPaymentRegistrationMode` (customer-wide, default `ReceiptPos`) and `GatewayReceiptAccountMapping.PaymentRegistrationMode` (per-gateway override). `GatewayReceiptAccountMapping.BankAccountRef` is replaced by two mode-specific optional fields, `PosRef` (`ReceiptPos`) and `BankAccountRef` (`ReceiptDraft`); `SepidarDbReceiptRepository.CreateBasedOnQuotationAsync` branches on the resolved mode instead of always writing a `ReceiptDraftEntity`. See `docs/specs/woo-quotation-receipt-flow.md` Stage 6 for the full rationale and the real ItPaj sample that drove this.
- Fixed a related bug found in the same sample: `ReceiptHeader.AccountSlRef` was set from `gateway.BankAccountRef` (never a valid `RPA.BankAccount` id) in both `SepidarDbReceiptRepository` and `SepidarDbPaymentNoticeAccountingRepository`; it is the receipt's credit SL code, so both now use `gateway.CreditAccountSLRef`.
- Bumped InvoiceService runtime version metadata to `1.0.119`.

## 0.4.29 (2026-09-24)

- Roadmap Feature 5 (`corevia-sync` — receipt creation after a WooCommerce pre-invoice succeeds) needs a caller-supplied idempotency guarantee on the standalone receipt endpoint, since a retry-capable caller (a sync pipeline) can legitimately re-attempt this call after losing the response to a genuinely-successful create. `POST /v1/api/Receipt` now accepts an optional `IdempotencyKey`; when present, `SepidarReceiptRepository.CreateStandaloneAsync` derives the Sepidar receipt `Guid` deterministically from it instead of a fresh `Guid.NewGuid()` every call — mirroring the same scheme `CreateBasedOnInvoiceAsync`'s own `BuildReceiptGuid` already uses. Omitting it keeps the previous non-idempotent behavior unchanged (no existing caller passes one today).
- Found and fixed a pre-existing bug while doing this: `SepidarDbReceiptRepository.CreateStandaloneAsync` only logged and returned its input unchanged — it never wrote anything to Sepidar, but reported success. This silently violated this repo's own `AGENTS.md` rule that unimplemented write paths must throw `NotImplementedFeatureException` (501), not succeed silently. It now throws that exception; only `SepidarRest` (the default provider) actually creates a standalone receipt today.
- Bumped InvoiceService runtime version metadata to `1.0.118`.

## 0.4.28 (2026-09-17)

- Replaced the hardcoded "force `EventBus:ConsumerEnabled=false` under `SepidarRest`" fix (0.4.27) with a general, config-driven rule in the shared `MessagingProvider`/`EventBus` libraries: `RabbitMqOptions` now tracks whether `RABBITMQ_HOST` was actually configured at all. If it was never configured, the EventBus consumer and publisher stay silently idle regardless of provider. If it was configured but `RABBITMQ_USERNAME`/`RABBITMQ_PASSWORD` are missing, they now log a clear, explicit error naming the incomplete secret instead of retrying forever against `localhost` or an unauthenticated broker. This applies uniformly to every service using these shared libraries, not just InvoiceService, and matches the standing rule that a capability's activation must be driven by its actual configuration, not by a provider-specific code branch.
- Removed the now-redundant `SepidarRestProvider_forces_eventbus_consumer_off_even_when_appsetting_enables_it` regression test (it encoded the reverted provider-based override).
- Bumped InvoiceService runtime version metadata to `1.0.117`.

## 0.4.27 (2026-09-17)

- Fixed the underlying reason RabbitMQ connectivity mattered at all for this deployment: `EventBus:ConsumerEnabled` is now forced to `false` whenever the active provider is `SepidarRest`, regardless of the appsetting value. The only consumer (`InvoiceApprovedReceiptHandler`) only ever receives events published by the CT handlers, and CT itself is registered exclusively in `SepidarDB` mode -- so on `SepidarRest` the consumer had nothing to ever receive and only produced a pointless `Connection refused` retry loop every 10 seconds. No RabbitMQ credentials are needed for a `SepidarRest` deployment as a result.
- Also fixed a pre-existing, unrelated compile break in `InvoiceService.Infrastructure.Tests` (missing `IInvoiceRepository.RefreshAsync`/`IReceiptRepository.CreateStandaloneAsync` fakes, a missing `using` for `PosServiceClient`/`ServiceClientsOptions`, a missing `IOptions<InvoiceAccountingOptions>` constructor argument, and a `Task<HttpResponseMessage>` wrapped in `Task.FromResult` by mistake) so the test project builds and runs again (27/28 passing; the one remaining failure predates this session and is unrelated -- it needs an invoice description routing key that the 2026-08-07 description-key-routing change requires and the test never set).
- Bumped InvoiceService runtime version metadata to `1.0.116`.

## 0.4.26

- Corrected POS receipt voucher accounting: the POS/bank settlement ledger is debited with the POS/bank detailed account, while the customer receivable ledger is credited with the customer detailed account. Both voucher rows now carry their correct detailed account.
- Receipt voucher header and both voucher-item descriptions are now written in Persian using the same receipt description.

## 0.4.25 (2026-09-17)

- Found the actual cause of the EventBus/RabbitMQ outage: beyond the missing `messaging` network (fixed previously), the `RABBITMQ_HOST` config key was never defined anywhere (not in `.env`, not in Consul), so `RabbitMqOptions.Host` fell back to the code default `localhost` and the in-container connection attempt was refused. Added the `RABBITMQ_HOST`/`RABBITMQ_PORT`/`RABBITMQ_USERNAME`/`RABBITMQ_PASSWORD` template to `.env`, matching the existing `RubikaBotService` pattern.
- **Open item:** the real `RABBITMQ_PASSWORD` value must still be written to Vault (`nikplus/online-shop/prd/invoice-service`); a direct write to production Vault was correctly blocked by this agent's safety policy and needs operator confirmation/execution.
- Bumped InvoiceService runtime version metadata to `1.0.113`.

## 0.4.24 (2026-09-17)

- Fixed EventBus/RabbitMQ connectivity bug: the `invoice-service` container in `docker-compose.yml` was only attached to the `services` and `data` networks, missing `messaging` (the network `rabbitmq` and `catalog-service` are actually on). As a result `EventBusConsumerHostedService` retried every 10 seconds with `Connection refused` and never consumed queue events (e.g. order→invoice). Added the `messaging` network to the container, matching the existing pattern in `CatalogService/docker-compose.yml`.
- Bumped InvoiceService runtime version metadata to `1.0.112`.

## 0.4.23 (2026-09-17)

- Fixed a production crash-loop bug: moved the `AddInvoiceCT` (Corevia Kit Change Tracking) call from outside the provider-selection branch into the `SepidarDB` branch. It previously ran unconditionally regardless of provider; on `srv-nikplus-155`, which uses `SepidarRest` with no CT-dedicated SQL Server, the background change-tracking reader crashed on an empty/invalid connection string, and because `HostOptions.BackgroundServiceExceptionBehavior = StopHost`, the whole process died (observed RestartCount: 2705+).
- Root cause and production evidence are recorded in [nikplus-sepidar-integration-incident-roadmap.md](../../../docs/roadmaps/services/nikplus-sepidar-integration-incident-roadmap.md).
- Bumped InvoiceService runtime version metadata to `1.0.111`.

## 0.4.22 (2026-09-16)

- Made POS receipt confirmation provider-aware: InvoiceService now relies on the provider's `IsSuccessful` outcome and no longer hard-codes SEP response code `00`, so a successful BehPardakht Mellat `100` callback can create the idempotent receipt after amount and transaction-reference validation.
- Bumped InvoiceService runtime version metadata to `1.0.110`.

## 0.4.21 (2026-09-10)

- Fixed SQL Server Change Tracking startup to be idempotent when CT is already enabled; the service no longer retries `ALTER DATABASE ... SET CHANGE_TRACKING = ON` and crashes with SQL error 5088.
- Bumped InvoiceService runtime version metadata to `1.0.108` and consumed `Corevia.Kit.CT.Providers.SqlServer` `1.0.1`.

## 0.4.20 (2026-09-09)
- Added the Windows Services hosting package required by the InvoiceService executable used by the Windows installer.
- Bumped InvoiceService runtime version metadata to `1.0.107`.

## 0.4.19 (2026-09-09)
- Switched InvoiceService to the published independent Kit CT packages instead of local Kit project references.
- Bumped InvoiceService runtime version metadata to `1.0.106`.

## 0.4.18 (2026-08-16)

- Fixed POS receipt accounting to stop creating `RPA.PaymentHeader` transfer records. POS receipts now create the receipt voucher directly: debit the invoice receivable ledger account with the customer detailed account and credit the ledger account mapped to the POS/bank settlement account without a customer detailed account.
- Added native Sepidar read-back of the POS/bank ledger mapping before writing the receipt voucher; ambiguous mappings fail explicitly instead of using the invoice account as a bank account.
- Bumped InvoiceService runtime version metadata to `1.0.93`.

## 0.4.17 (2026-08-16)

- Fixed POS-confirmed receipt persistence to write `RPA.ReceiptPos` using the configured Sepidar POS reference instead of creating a bank-account draft.
- Added separate `InvoiceApproval:ReceiptPosRef` and preserved `InvoiceApproval:ReceiptBankAccountRef` for direct receipts.
- Bumped InvoiceService runtime version metadata to `1.0.92`.

## 0.4.16 (2026-08-11)

- Added customer-scoped POS device support to the approved-invoice flow. InvoiceService now sends the selected POS `DeviceCode` to the current POS callback contract, resolves a default device from `InvoiceApproval:PosDevices`, and supports `POS_DEVICE:<code>` or unambiguous `POS_TYPE:<type>` selectors in invoice descriptions.
- Bumped InvoiceService runtime version metadata to `1.0.76`.

## 0.4.15 (2026-08-09)

- Fixed the SepidarDB `BasedOnQuotation` write path: it now copies the complete quotation header and items, resolves quotation business IDs correctly, allocates invoice and item IDs through `FMK.spGetNextId`, uses a serializable application-locked transaction, and prevents duplicate invoices for the same quotation. Bumped runtime version metadata to `1.0.72`.

## 0.4.14 (2026-08-07)

- Added description-key routing for the approved-invoice mechanism.
- Added `InvoiceApproval:PosAndPaymentGatewayKey`, `InvoiceApproval:PosOnlyKey`, and `InvoiceApproval:ReceiptOnlyKey` runtime settings. `ReceiptOnlyKey` creates a direct approved receipt and continues receipt CDC/accounting; no key leaves the mechanism inactive.
- Disabled the approval-to-POS/receipt mechanism when none of the three configured keys is present in the invoice description.
- Added the invoice description to `InvoiceApprovedIntegrationEvent` so CDC-originated approval events preserve the routing input.
- Documented the complete invoice approval -> POS -> payment notice -> customer detailed-account deduction flow and its `SepidarDB`-only accounting boundary.
- Bumped InvoiceService runtime version metadata to `1.0.49`.

## 0.4.13 (2026-07-07)

- Added the deterministic POS `RequestId` to the `/v1/api/pos/purchase/callback` initiation contract so the POS adapter can reject duplicate terminal starts.
- Added the Invoice-owned opaque-token POS callback adapter and pending-payment cache state.
- Added `INVOICE_BASE_URL` runtime configuration for callback URL construction.
- Bumped InvoiceService runtime version metadata to `1.0.47`.

## 0.4.12 (2026-07-06)

- Added deterministic POS confirmation idempotency by invoice/request/transaction reference for automatic receipt creation.
- Hardened POS confirmation policy scope parsing for space-delimited service-token scopes.
- Bumped InvoiceService runtime version metadata to `1.0.46`.

## 0.4.11 (2026-07-06)

- Deferred automatic payment notice creation until authenticated POS payment confirmation.
- Added InvoiceService-to-POS M2M initiation with `pos.payment.start` and a POS-only webhook policy requiring `pos-service` plus `invoice.payment.confirm`.
- Added strict paid-amount and terminal-reference validation.
- Bumped InvoiceService runtime version metadata to `1.0.45`.

## 0.4.10 (2026-06-21)
- Added SepidarDB-only consumption of `PaymentNoticeApprovedIntegrationEvent` to apply approved payment notices to the invoice customer's detailed account balance idempotently.
- Bumped InvoiceService runtime version metadata to `1.0.44`.

## 0.4.9 (2026-06-21)
- Added CDC-based `PaymentNoticeApprovedIntegrationEvent` publishing for approved `RPA.ReceiptHeader` insertions and state transitions.
- Added the `ApprovedReceipt` CDC mapping, EventBus publisher handler, and runtime entity-type defaults for the payment notice approval watch.
- Bumped InvoiceService runtime version metadata to `1.0.43`.

## 0.4.8 (2026-06-19)
- Added CDC-based `InvoiceApprovedIntegrationEvent` publishing for `SLS.Invoice` status transitions into `InvoiceApproval:ApprovedStateRefs`.
- Added `InvoiceService.Contracts`, EventBus/RabbitMQ registration, invoice CDC mapping, and non-secret CDC/EventBus runtime defaults.
- Bumped InvoiceService runtime version metadata to `1.0.40`.

## 0.4.7 (2026-04-28)
- Fixed the deduplicated invoice identity fallback key to use `DateTime.Ticks` instead of the non-existent `UtcTicks`, so Sepidar invoice self-service and purchase-analysis compile again in CI.
- Bumped InvoiceService runtime version metadata to `1.0.37`.

## 0.4.6 (2026-04-28)
- Fixed the Sepidar invoice cache dedupe sort so nullable numeric `Number` ordering compiles and invoice self-service/purchase-analysis can still run over the deduplicated cache.
- Bumped InvoiceService runtime version metadata to `1.0.36`.

## 0.4.5 (2026-04-28)
- Deduplicated cached Sepidar invoices before paginating/self-service analysis so repeated upstream rows no longer inflate `TotalCount`, repeat invoices across pages, or double-count purchase-analysis inputs.
- Bumped InvoiceService runtime version metadata to `1.0.35`.

## 0.4.4 (2026-04-23)
- Removed forced `fresh=true` customer refresh from `Me/Invoices` lookups so invoice self-service can rely on the cache-backed `Customer/ByPhone` contract instead of hitting Sepidar on every request.

## 0.4.3 (2026-04-15)
- Completed runtime operational re-sync for InvoiceService on production host:
  - fixed missing `CONSUL_HTTP_TOKEN` and `VAULT_TOKEN` injection in deployed Invoice `.env`,
  - removed misplaced sensitive keys from Consul app-config (`redis-*`, `sqlserver-*`, and invalid `service-auth-client-id`),
  - synchronized canonical secrets in Vault (`REDIS_*`, `SQLSERVER_*`, `SERVICE_AUTH_CLIENT_SECRET`, `JWT_SECRET`, `CACHE_ENCRYPTION_KEY`),
  - added correct non-sensitive config key `service-auth/client-id` in Consul,
  - registered canonical Consul discovery entry `nikplus-prd-online-shop-invoice-service-5272` with passing `/health` check.

## 0.4.2 (2026-04-15)
- Migrated local runtime defaults to centralized bootstrap-only `.env` (Consul/Vault providers + fallback URLs only).
- Removed direct base URLs from `appsettings.json` and completed `ServiceDiscovery:Services` defaults for `Sepidar`, `Identity`, `Customer`, `Order`, and `Catalog`.
- Added missing `ServiceDiscoveryExtension` project references in Invoice projects that consume discovery contracts.
- Updated `deploy:invoice-service` CI job to inject shared centralized provider keys and derive service suffix paths (`.../invoice-service`).
- Added service-specific runtime migration checklist docs (`InvoiceService/docs/RUNTIME_MIGRATION_CHECKLIST.md` + `.fa.md`).

## 0.4.1 (2026-04-12)
- Migrated API startup bootstrap to `ConfigLoaderExtension` so centralized Consul/Vault values are merged before option binding.
- Preserved discovery-first downstream URL resolution with environment/base URL fallback only for provider outages.

## 0.4.0 (2026-02-18)
- Improved purchase-analysis timeframe boundaries for month/3-month/6-month windows.
- Reduced timeout risk by fetching missing invoice items concurrently.

## 0.3.0 (2026-02-17)
- Replaced generic baseline with service-logic aware spec content.
- Added explicit responsibility/dependency/negative-scenario contract notes.

## 0.2.0 (2026-02-17)
- Completed service-level baseline specs (`overview`, `contracts`, `acceptance`).

## 0.1.0
- Initial service-level spec baseline.
- Added `sepidar.invoices.write` to the InvoiceService write policy so the service's canonical M2M client can execute SepidarDB invoice and receipt flows.
- Fixed direct SepidarDB quotation conversion to leave the optional `OrderRef` null when the quotation has no source order, avoiding the `DST.Order` foreign-key violation.
