[فارسی](./contracts.fa.md)

# InvoiceService Contracts Spec

For the Woo quotation flow, see [cross-service contract](../../../docs/specs/woo-quotation-receipt-flow.md). Receipt creation is shared but its real invoice reference is optional: the existing invoice/POS path keeps its actual reference, while a quotation-origin receipt has none. Its event/receipt/voucher handling must be idempotent across redelivery and concurrent workers. Both debit and credit SL/DL references for the new flow come only from validated customer-scoped Consul-first configuration; missing mapping fails closed. This behavior is not implemented or enabled yet.

For the corrected Woo quotation-origin contract, see [the cross-service flow](../../../docs/specs/woo-quotation-receipt-flow.md). The existing invoice-bound receipt and its CT correlation stay unchanged. The reverted ad-hoc standalone `SepidarDB` writer is not the target implementation. The new quotation flow must have its own correlation and explicit Consul-first debit/credit SL/DL mappings; it is not implemented yet.

## Sepidar01 read-only receipt audit (2026-09-23)

The customer confirmed `Sepidar01` is the active current-fiscal-year database and `Sepidar02` archives prior fiscal years. Standalone receipt writes must target only the configured active database; the archive is not an acceptance or write target. Read-only queries against `Sepidar01` confirmed `RPA.ReceiptHeader`, `RPA.ReceiptDraft`, `GNR.Party`, and `FMK.FiscalYear`. All 4,210 observed bank-draft receipt headers (`Type=1`, `ItemType=8`) had drafts summing to `TotalAmount` and `State=2`; there were no `State=0` receipts in the database. All 4,625 drafts in this shape had a bank-account reference, positive amount, and matching header/draft currency and rate. `Guid` has no unique index, so retry locking and lookup need explicit source verification. This audit was read-only and does not establish runtime acceptance; the current 501 behavior remains authoritative until implementation and verification are complete.


## API Base
- `http://<host>:5272/v1/api`

## Sepidar document numbering
- `FMK.spGetNextId` allocates primary-key IDs only. It is not the allocator for a business/display document number, and its result must never be copied into `Number`.
- Invoice, receipt, and party-settlement `Number` values are allocated independently within the relevant fiscal year, serialized by a transaction-owned application lock.
- Vouchers allocate `Number` and unique `ReferenceNumber` independently within the fiscal year; `DailyNumber` is independently allocated for the normalized business date. `VoucherId` remains a primary key obtained only through `FMK.spGetNextId`.
- Do not renumber existing documents during a repair. A failed write must remain retryable without producing partial or duplicate receipt, voucher, or settlement records.

## Core Contract Areas
- Invoices list/detail
- Purchase-analysis endpoint
- Paged response contract
- Create invoice from quotation

## Status And Error Contract
- Validation/business input errors: 400
- Unauthorized/forbidden: 401/403
- Not found: 404
- Business conflict: 409
- Not implemented (explicit): 501
- `Me/Invoices` must resolve the current customer through cache-backed `GET /v1/api/Customer/ByPhone/{phone}` and must not force Sepidar refresh (`fresh=true`) on the hot path.
- Standalone receipt creation must accept an optional `CustomerId` Sepidar `customer` BusinessId. When `CustomerId` is present it is validated and used directly; phone lookup is only the fallback path. The resolved id must validate as a Sepidar `customer` BusinessId before it is accepted for Sepidar receipt writes.
- `GET /v1/api/Me/Invoices` must paginate unique invoices only; duplicate rows from the Sepidar list cache must not inflate `TotalCount`, repeat page-one invoices on every page, or duplicate invoice rows inside purchase-analysis windows.
- `POST /v1/api/Invoice/BasedOnQuotation` must convert a Sepidar quotation business id to provider id and call SepidarGateway with `POST /v1/api/Invoices/BasedOnQuotation/` using body field `QuatationID`. Sepidar's official contract uses the misspelled `QuatationID`; sending `QuotationID` makes the provider bind an empty quotation id and return 404, leaving successful checkout payments with receipt but without invoice or invoice SMS.
- If Sepidar rejects `BasedOnQuotation` after a successful checkout receipt has already been registered, InvoiceService must refresh invoice data and recover an existing invoice by `QuotationRef` before failing. This keeps retry/idempotency paths from leaving payments with receipt but without `InvoiceId` when Sepidar created or already has the invoice.
- If Sepidar still rejects `BasedOnQuotation`, InvoiceService must preserve the provider's actionable Persian message in the controlled error response instead of replacing it with a generic English message.
- Checkout invoice orchestration must not use `BasedOnQuotation` as the primary Sepidar write path. The verified successful flow is: create/open Sepidar quotation, register standalone customer receipt, create a direct invoice from resolved order lines, then close the Sepidar quotation. Direct invoice writes must carry the same sale line pricing and required item fields (`Items`, `Items[].UnitPrice`, `Items[].StockRef`) used by the order.
- The reason for avoiding `BasedOnQuotation` is operationally verified provider behavior: the same product `90001463` and price that succeeded through direct `POST /v1/api/Invoices` failed through SepidarGateway and direct Sepidar REST `BasedOnQuotation` with the Persian price-below-purchase validation error.
- Standalone Sepidar receipt payloads must send the receipt draft collection in both `Draft` and `Drafts`. Live/direct Sepidar tests showed the operational endpoint can fail when only one spelling is provided.
- `POST /v1/api/Receipt` (standalone) accepts an optional `IdempotencyKey`. When present, the Sepidar receipt `Guid` is derived deterministically from it (same SHA-256-based scheme `BasedOnInvoice` already uses for its own default key) so a caller retrying the same logical receipt after a lost response does not create a duplicate in Sepidar. When absent, the previous behavior (a random `Guid` per call, no idempotency) is unchanged - this field is additive and optional for backward compatibility with existing callers.
- The `SepidarDB` provider does not implement standalone receipt creation (`CreateStandaloneAsync`) yet; it returns `501 Not Implemented` rather than silently succeeding without writing anything. Only `SepidarRest` (the default provider) creates a real receipt for this endpoint today.
- Standalone checkout receipt orchestration must not depend only on phone lookup when the payment/order already has a Sepidar customer business id available. The microservice curl comparison showed `ByPhone` can return 404 for the payment phone while the order's customer id is valid for Sepidar receipt/invoice writes.
- Direct invoice writes must preserve full Sepidar line pricing semantics. Operational comparison showed that sending only `UnitPrice` at line level can still trigger Sepidar's price-below-purchase validation, while the successful direct SepidarGateway payload carried full line price fields including `Fee`, `Price`, `NetPrice`, and `ConsumerFee`. `ConsumerFee` must be populated from the same accepted line fee used for `Fee`/`UnitPrice`.
- Successful invoice writes must best-effort refresh the invoice cache so `GET /v1/api/Me/Invoices` can show invoices rather than stale pre-write snapshots.
- Direct invoice writes must send `Items[].StockRef` resolved from each invoice line's Sepidar stock BusinessId. If a checkout/order item has no resolvable stock id, InvoiceService must reject before calling Sepidar instead of sending an empty warehouse code that leaves successful payments without invoice, receipt, quotation close, or invoice SMS.
- `InvoiceDto.StatusCode` is deprecated and must not be used for user-facing invoice status. SepidarGateway does not document a stable invoice status field for `GET /v1/api/Invoices` responses. InvoiceService keeps `StatusCode` only as a compatibility/anti-corruption-layer field for legacy Sepidar database mappings and must not assign business meaning to it until an upstream contract is documented.

## Data Contract Rule
- External contracts must not leak provider/internal identifiers.
- Swagger payload schema must match actual HTTP payload.

## CT Integration Event Contract
- When `CT:Enabled=true`, changes on `SLS.Invoice` are monitored through SQL Server Change Tracking.
- `InvoiceApprovedIntegrationEvent` is published through `IEventBus` when the current invoice row is in one of `InvoiceApproval:ApprovedStateRefs`.
- The default approved state is `2`; deployed runtime config must override `InvoiceApproval:ApprovedStateRefs` if the target Sepidar installation uses a different approved state reference.
- Change Tracking supplies the current row only; the handler must therefore use current-state and idempotent processing and must not depend on a before image.
- The event is routed by the shared EventBus as `event.invoiceservice.invoiceapprovedintegrationevent` when `RoutingKeyPrefix=event`.
- Event payload fields: `InvoiceId`, `Number`, `Date`, `CustomerId`, `OrderId`, `PreviousStatusCode`, `ApprovedStatusCode`, `NetPrice`.
- The event also carries the persisted invoice `Description`; the approval/payment mechanism must use it for execution-mode routing.
- `InvoiceId`, `CustomerId`, and `OrderId` are Corevia business ids, not raw Sepidar primary keys.
- Publisher-side event auth is enabled through `AddServiceEventAuth()` before EventBus registration and `ServiceAuth:EventAuthEnabled=true`.
- SQL Server, RabbitMQ, and service-auth credentials must be loaded from the service secret path. No raw credentials are allowed in source config or docs.

## Payment Notice Approval Event Contract
- When `CT:Enabled=true`, changes on `RPA.ReceiptHeader` are monitored through SQL Server Change Tracking with service entity type `ApprovedReceipt`.
- `PaymentNoticeApprovedIntegrationEvent` is published through `IEventBus` only when a Corevia-owned payment notice (deterministic `corevia-invoice-receipt-<invoice-id>` Guid) is inserted with `RPA.ReceiptHeader.State=InvoiceApproval:ReceiptApprovedStateRef`. Native Sepidar receipts are outside this workflow.
- If automatic payment notice creation runs with `InvoiceApproval:CreateApprovedReceiptOnApproval=false`, the inserted payment notice remains draft/default with `RPA.ReceiptHeader.State=InvoiceApproval:ReceiptDefaultStateRef` and must not publish `PaymentNoticeApprovedIntegrationEvent` at insert time.
- The same event is published when a payment notice Change Tracking update exposes the approved current `State`.
- The default approved payment notice state is `2`; deployed runtime config must override `InvoiceApproval:ReceiptApprovedStateRef` if the target Sepidar installation uses a different approved state.
- The event is routed by the shared EventBus as `event.invoiceservice.paymentnoticeapprovedintegrationevent` when `RoutingKeyPrefix=event`.
- Event payload fields: `ReceiptId`, `InvoiceId`, `Number`, `Date`, `ApprovedStatusCode`, `TotalAmount`, `ReceiptAmount`, `Description`.
- `ReceiptId` and `InvoiceId` are Corevia business ids, not raw Sepidar primary keys. `InvoiceId` is populated only when the receipt `Guid` follows the automatic invoice receipt key format.
- When the active provider is `SepidarDB`, InvoiceService must consume `PaymentNoticeApprovedIntegrationEvent`, resolve the payment notice to its invoice, resolve the invoice to `SLS.Invoice.CustomerPartyRef`, and update the customer's detailed-account balance through `GNR.Party.CustomerRemaining`.
- Approved payment notice accounting must subtract the persisted invoice `NetPrice` from `GNR.Party.CustomerRemaining`; if `NetPrice` is unavailable, the handler may fall back to the event receipt amount and then total amount.
- The accounting application must be idempotent per `RPA.ReceiptHeader.ReceiptHeaderId`. Replaying the same event must not subtract the customer balance more than once.
- The idempotency marker is stored in a Corevia-owned SQL table (`Corevia.InvoicePaymentNoticeAccountingApplied`) and must not add metadata columns to Sepidar-owned tables.
- Direct SepidarDB accounting writes must run inside a serializable transaction and acquire an application lock for the receipt-specific accounting path.

## Automatic Receipt Creation Contract
- The execution mechanism is opt-in by invoice description. `InvoiceApproval:PosAndPaymentGatewayKey` selects POS plus the reserved future payment-gateway/SMS path, `InvoiceApproval:PosOnlyKey` selects POS only, and `InvoiceApproval:ReceiptOnlyKey` selects direct receipt creation without POS or gateway. If none of the three configured keys occurs in `Description`, the handler must stop before reading the invoice or calling POS.
- Customer document/accounting stages are independent from `Description`; no accounting-stage key or marker may be written to invoice descriptions. `Description` is reserved for payment/receipt routing keys only (`RECEIPT_ONLY`, `POS_ONLY`, or POS+gateway).
- The post-approval workflow is dependency-driven: create the invoice voucher when `InvoiceVoucher` is configured, create the receipt, create its accounting voucher, then allow the approved-receipt CT event to perform the final detailed-account deduction. A POS receipt is recorded through `RPA.ReceiptHeader` plus `RPA.ReceiptPos`; the receipt voucher debits the POS/bank settlement account with the POS/bank DL and credits the invoice receivable account with the customer DL. Both voucher rows must have their correct detailed account, and it must not create an `RPA.PaymentHeader` transfer record. Payment-notice processing never creates missing prerequisite vouchers.
- `InvoiceAccounting:Stages` is customer policy: Corevia uses `InvoiceVoucher`, `ReceiptVoucher`, `PaymentNotice`, and `DetailedAccountDeduction`; Nikplus omits `InvoiceVoucher` and uses the other three. The runtime dependency order is fixed and is independent of invoice `Description`.
- `InvoiceAccounting:StageModes` is the customer-scoped ownership policy for each stage. Supported values are `CoreviaManaged`, `ExternalManaged`, `ExternalRequiredWait`, and `Disabled`. `Stages` remains a backward-compatible shorthand: an enabled stage without an explicit mode is `CoreviaManaged`.
- `CoreviaManaged` may create the stage document, `ExternalManaged` never creates it and requires the external prerequisite before downstream processing, and `ExternalRequiredWait` never creates it and requeues the event with an explicit pending-prerequisite error until the external document exists. `Disabled` skips the stage.
- Before receipt voucher or payment-notice processing, invoice and receipt accounting-voucher prerequisites are validated according to the configured owner. Detailed-account deduction is skipped when its owner is external or the stage is disabled; it is applied idempotently only when `DetailedAccountDeduction=CoreviaManaged`.
- Every step validates its prerequisites before allowing the next step. A missing invoice voucher blocks receipt-voucher creation and payment-notice processing; a missing receipt voucher blocks payment-notice processing. The final `GNR.Party.CustomerRemaining` deduction is mandatory after validation and remains idempotent.
- `ReceiptOnlyKey` must skip POS and gateway initiation, create an approved receipt directly, and allow receipt CT/payment-notice accounting to deduct the customer detailed balance. The two POS modes defer receipt creation until successful POS confirmation. InvoiceService sends the configured POS `DeviceCode` to `/v1/api/pos/purchase/callback`; the device is resolved from `InvoiceApproval:PosDevices` and `DefaultPosDeviceCode`.
- Each customer configures supported POS devices as `{ Code, Type }` entries. With multiple devices, the invoice description may select one with `POS_DEVICE:<code>` or an unambiguous provider type with `POS_TYPE:<type>`; with no selector, `DefaultPosDeviceCode` is used. With exactly one configured device, it is used automatically and a selector is optional. Unknown or ambiguous selectors stop the POS request without fallback.
- When `InvoiceApproval:CreateReceiptOnApproval=true`, InvoiceService must consume `InvoiceApprovedIntegrationEvent`, read the persisted invoice, and call POS instead of creating a payment notice immediately.
- The POS request targets the local POS callback endpoint `/v1/api/pos/purchase/callback` and includes the deterministic `RequestId` for idempotency. This callback-start endpoint is tokenless by its current contract, so InvoiceService must not acquire an Identity M2M token before dispatch.
- Before calling POS, InvoiceService must create a pending POS payment record keyed by a cryptographically random callback token. The callback URL must be built from `INVOICE_BASE_URL` as `/v1/api/PosPaymentWebhook/Callback/{callbackToken}`.
- The POS callback adapter endpoint is intentionally Invoice-owned and does not require a POS M2M token because the current POS callback contract cannot attach one. It must validate the opaque token, pending request, provider-reported successful outcome, approved amount, and transaction reference before creating any receipt. `ResponseCode` is provider-owned diagnostic data and must not be interpreted as a fixed SEP code by InvoiceService.
- A terminal decline is a completed business outcome: InvoiceService logs it and does not create a receipt or throw solely to requeue the approval event. Transport/authentication failures remain retryable failures.
- POS confirmation is accepted only at `POST /v1/api/PosPaymentWebhook/Confirm` with a service token whose `client_id` is exactly `pos-service` and whose scopes contain `invoice.payment.confirm`.
- A successful confirmation must include `RequestId`, `InvoiceId`, a positive `Amount`, `TransactionReference`, and `IsSuccessful=true`. The POS provider determines success for its terminal type (for example, SEP and BehPardakht Mellat use different response-code conventions); InvoiceService must not hard-code one provider's response code. The paid amount must exactly equal the persisted invoice amount.
- Successful confirmation receipt creation must be idempotent for the invoice/POS request/transaction reference combination. Repeated callbacks for the same combination must return the existing receipt path and must not insert duplicate Sepidar receipt rows.
- The protected `Confirm` endpoint remains the future direct POS-to-Invoice contract for a POS-owned authenticated callback implementation; the current no-POS-change flow must use the adapter callback endpoint.
- SuperAdmin or broad `invoice.write` tokens must not authorize the POS confirmation webhook.
- Runtime configuration must set `InvoiceApproval:ReceiptBankAccountRef` to a valid Sepidar bank account id for direct receipts and `InvoiceApproval:ReceiptPosRef` to a valid Sepidar POS id for POS-confirmed receipts.
- `InvoiceApproval:CreateApprovedReceiptOnApproval` defaults to `true`; when enabled, automatic receipts must be written to `RPA.ReceiptHeader.State` with `InvoiceApproval:ReceiptApprovedStateRef` (actual local Sepidar schema verified on 2026-06-21).
- If `InvoiceApproval:CreateApprovedReceiptOnApproval=false`, automatic receipts must be written to `RPA.ReceiptHeader.State` with `InvoiceApproval:ReceiptDefaultStateRef`; the verified default/unapproved state is `1`.
- Receipt creation is idempotent by invoice: if `RPA.ReceiptHeader.Guid` already has the deterministic invoice receipt key, the handler must return the existing receipt and must not insert another `RPA.ReceiptHeader` or `RPA.ReceiptDraft`.
- New Sepidar table records must allocate primary keys through `FMK.spGetNextId`; implementations must not derive ids with `MAX(id) + 1`.
- When `InvoiceApproval:SettleInvoiceRemainderAfterReceipt=true`, the approved invoice-receipt flow must create one `RPA.PartyAccountSettlement` header and exactly two `RPA.PartyAccountSettlementItem` rows: invoice debit (`DebitEntityType=1`, invoice id) and receipt credit (`CreditEntityType=23`, receipt id), with equal amounts. Every table primary key is independently allocated by `FMK.spGetNextId` using that table's qualified name and primary-key field; this requirement does not conflate a primary-key id with the document's separate display `Number`.
- Settlement creation runs after the receipt and its configured accounting stage are saved but before the same serializable receipt transaction commits. This prevents receipt CT from observing an approved receipt before its remainder link exists. A replay validates the existing header/items and does not duplicate them. Missing, partial, mismatched, non-approved, or already-over-settled records fail closed without inserting rows. The settlement business date is normalized to the receipt's calendar day; audit timestamps retain their actual time.
- Settlement is opt-in and customer-scoped. The default is disabled; providers that do not support this SepidarDB write must report it as not implemented rather than silently succeeding.
- Direct SepidarDB writes must run inside a serializable transaction and acquire an application lock for the invoice-specific receipt creation path.
- Automatic receipts write `RPA.ReceiptHeader` plus at least one `RPA.ReceiptDraft`; the draft amount is the persisted invoice `NetPrice` unless an explicit draft amount was supplied by the caller.
- `EventBus:ConsumerEnabled=true` is required for InvoiceService to listen to approval events through the shared EventBus consumer.

## Last Updated
- 2026-09-16
