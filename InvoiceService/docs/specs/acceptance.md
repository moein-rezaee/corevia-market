[فارسی](./acceptance.fa.md)

# InvoiceService Acceptance Spec

The quotation-origin flow in [the cross-service contract](../../../docs/specs/woo-quotation-receipt-flow.md) is a separate pending acceptance set. Existing invoice-CT/POS regression scenarios must remain green; a receipt produced from a quotation must have no invoice reference and must not be silently skipped by the existing invoice-only receipt CT correlation.
Duplicate and concurrent event delivery must produce one quotation receipt and one accounting voucher; retries resume incomplete stages. The POS receipt retains its real invoice reference. Missing or invalid customer Consul mapping for any debit/credit SL/DL reference must fail before a new-flow receipt/voucher is written. These scenarios are not yet verified.

For each Woo quotation description, Sync writes a structured `PAYMENT_CAPTURED:0|1` and raw `GATEWAY:<percent-encoded payment_method slug>` marker before the human-readable description; it adds `TRANSACTION_ID:<percent-encoded transaction_id>` only when payment was captured. An unpaid order still carries `GATEWAY` so OrderService can register the configured intermediary, but InvoiceService must skip receipt creation on `PAYMENT_CAPTURED:0`. A paid order must decode both marker values before matching the customer gateway map and saving the original transaction ID. Missing or unmapped gateway markers fail closed. End-to-end runtime acceptance is still pending.


## Positive Scenarios
- Core read scenarios return expected payload and status.
- Core write scenarios persist and return expected success status.
- Every Sepidar write path allocates primary keys with `FMK.spGetNextId` and business `Number` separately. Voucher `Number`, `ReferenceNumber`, and date-scoped `DailyNumber` are never copied from `VoucherId`.
- Concurrent Corevia writes in one numbering scope receive distinct business numbers; voucher daily numbers are distinct for the same normalized date.
- Retrying a failed approved POS callback creates at most one receipt, receipt voucher, and settlement; it preserves historical numbers and sets invoice remainder to zero only after confirmed payment.

## Negative Scenarios
- Invalid timeframe/filters return 400
- Upstream failures map to deterministic errors

## Operational Scenarios
- Service starts with expected env and compose configuration.
- Health endpoint stays stable under normal load.
- `GET /v1/api/Me/Invoices` resolves customer identity without forcing `fresh=true` on every request.
- If a cached customer snapshot exists, `Me/Invoices` completes without Sepidar refresh latency.
- If Sepidar cache contains duplicate invoice rows, `GET /v1/api/Me/Invoices` still returns the correct unique `TotalCount`, numbered pages do not repeat page-one invoices, and purchase-analysis does not double-count duplicated invoice snapshots.
- When `CT:Enabled=true`, a Change Tracking change for `SLS.Invoice` publishes `InvoiceApprovedIntegrationEvent` when the current row is in an approved `StateRef`.
- If an invoice update keeps `StateRef` unchanged or changes between non-approved states, no approval event is published.
- The published `InvoiceApprovedIntegrationEvent` carries the invoice `Description` used for execution-mode routing.
- If `Description` contains none of `InvoiceApproval:PosAndPaymentGatewayKey`, `InvoiceApproval:PosOnlyKey`, or `InvoiceApproval:ReceiptOnlyKey`, the approval consumer performs no invoice read, POS call, receipt creation, or payment-notice accounting; the invoice remains an invoice-only issuance.
- If `Description` contains `InvoiceApproval:ReceiptOnlyKey`, the approval consumer creates an approved receipt directly without POS or payment gateway, and the receipt CT/payment-notice accounting flow continues.
- If `Description` contains `InvoiceApproval:PosOnlyKey`, only the POS path is selected; if it contains `InvoiceApproval:PosAndPaymentGatewayKey`, POS is selected and the gateway/SMS branch remains reserved for a later implementation.
- The publish path uses `IEventBus.PublishAsync` and does not call RabbitMQ directly from the CT handler.
- When `InvoiceApproval:CreateReceiptOnApproval=true`, consuming `InvoiceApprovedIntegrationEvent` starts POS for the two POS modes and does not create a Sepidar receipt before confirmation; `ReceiptOnlyKey` creates the approved Sepidar receipt directly.
- The InvoiceService POS client calls the existing local POS `/v1/api/pos/purchase/callback` endpoint with `AmountInRials` and an opaque InvoiceService callback URL. This callback-start endpoint does not require an M2M bearer token, so dispatch must not depend on Identity discovery.
- The POS client sends the customer-resolved `DeviceCode`; with multiple configured devices, `POS_DEVICE:<code>` selects an exact device and `POS_TYPE:<type>` is accepted only when it matches one configured device. Without a selector, `DefaultPosDeviceCode` is used, or the sole configured device is selected automatically.
- If `INVOICE_BASE_URL` is missing, InvoiceService fails explicitly before starting POS payment because POS cannot call back to the adapter.
- The adapter endpoint rejects missing, unknown, or expired callback tokens and never trusts invoice ids or amounts from the public callback URL.
- A declined terminal result creates no receipt and does not cause an automatic terminal retry; callback/transport failures may retry using the POS request-id state.
- The POS confirmation webhook rejects missing/invalid tokens, tokens not owned by `pos-service`, and tokens without `invoice.payment.confirm`.
- The POS confirmation webhook rejects missing transaction references, unsuccessful provider results, and paid amounts that do not exactly match the persisted invoice amount. A successful SEP result and a successful BehPardakht Mellat result must both create the same idempotent receipt flow even though their response codes differ.
- A valid POS confirmation creates the Sepidar receipt idempotently for the persisted invoice.
- Repeating the same POS confirmation callback with the same `RequestId`, `InvoiceId`, and `TransactionReference` returns the same receipt outcome and does not create another Sepidar receipt.
- Repeating the same POS adapter callback after the pending request is completed is accepted and does not create another Sepidar receipt.
- Replaying the same approval event for an invoice that already has the deterministic receipt `Guid` in `RPA.ReceiptHeader` does not create duplicate receipt or draft rows.
- Two `POST /v1/api/Receipt` (standalone) requests carrying the same `IdempotencyKey` resolve to the same deterministic Sepidar receipt `Guid`; two requests with no `IdempotencyKey` (or different ones) are not required to, and behave as before this change (each gets its own random `Guid`).
- `POST /v1/api/Receipt` (standalone) against a deployment configured for the `SepidarDB` provider returns `501 Not Implemented` rather than a `201 Created` with no receipt actually written anywhere.
- By default, automatic receipt creation writes `InvoiceApproval:ReceiptApprovedStateRef` to `RPA.ReceiptHeader.State`.
- Every business `Date` InvoiceService writes directly through the `SepidarDB` provider for invoices, receipts/drafts/POS rows, and receipt/invoice voucher headers is a calendar-day value (`DateTime.Date`, with time `00:00:00`). `CreationDate` and `LastModificationDate` remain actual write timestamps.
- If `InvoiceApproval:CreateApprovedReceiptOnApproval=false`, automatic receipt creation writes `InvoiceApproval:ReceiptDefaultStateRef` to `RPA.ReceiptHeader.State`.
- Receipt and receipt draft ids are allocated through `FMK.spGetNextId`, never by querying the current max id.
- With `InvoiceApproval:SettleInvoiceRemainderAfterReceipt=false` (default), existing customer receipt flow remains unchanged and no party-account settlement is added by this feature.
- With `InvoiceApproval:SettleInvoiceRemainderAfterReceipt=true`, a successful approved invoice receipt is committed atomically with exactly one `RPA.PartyAccountSettlement` and its matching invoice-debit and receipt-credit rows. The header id and both item ids are separately allocated through `FMK.spGetNextId` using their own qualified table names; display `Number` is stored separately from those primary keys. CT must not observe the approved receipt until these records are committed together.
- Replaying the same approved receipt after a retry validates the existing settlement and adds no duplicate header/items. An existing partial/conflicting link, non-approved receipt, non-matching receipt/invoice amount, or invoice remainder that does not equal the receipt amount fails closed without modifying Sepidar.
- Settlement header `Date` equals the receipt business date at midnight; creation/modification audit fields retain their actual timestamps.
- Direct receipt mode requires a valid `InvoiceApproval:ReceiptBankAccountRef`; POS-confirmed receipt mode requires a valid `InvoiceApproval:ReceiptPosRef`. Missing values fail explicitly before writing Sepidar records.
- If approved receipt creation is enabled and `InvoiceApproval:ReceiptApprovedStateRef` is missing or zero, the event handler fails with an explicit configuration error before writing Sepidar records.
- When `CT:Enabled=true`, an insert Change Tracking row for a Corevia-owned `RPA.ReceiptHeader` (the deterministic `corevia-invoice-receipt-<invoice-id>` Guid) with `State=InvoiceApproval:ReceiptApprovedStateRef` publishes `PaymentNoticeApprovedIntegrationEvent`. Native Sepidar receipts do not publish this event.
- When `InvoiceApproval:CreateApprovedReceiptOnApproval=false`, the automatic receipt insert uses `InvoiceApproval:ReceiptDefaultStateRef` and does not publish `PaymentNoticeApprovedIntegrationEvent` until a later CT update exposes the approved current state.
- When `CT:Enabled=true`, a Change Tracking update for `RPA.ReceiptHeader` publishes `PaymentNoticeApprovedIntegrationEvent` when the current row is in the approved state.
- Change Tracking does not provide a before image; payment-notice handling evaluates only the current `State` in each change and remains idempotent at the accounting boundary.
- The payment notice approval publish path uses `IEventBus.PublishAsync` and exposes receipt/invoice identifiers as Corevia business ids.
- When `ServiceProvider:DefaultProvider=SepidarDB`, consuming `PaymentNoticeApprovedIntegrationEvent` resolves the receipt to the invoice, resolves the invoice customer, and subtracts the invoice amount from `GNR.Party.CustomerRemaining`.
- Replaying the same `PaymentNoticeApprovedIntegrationEvent` for the same `ReceiptId` does not subtract `GNR.Party.CustomerRemaining` again.
- The approved payment notice accounting write uses a serializable transaction, receipt-specific application lock, and a persistent Corevia idempotency marker.

## Last Updated
- 2026-09-16
