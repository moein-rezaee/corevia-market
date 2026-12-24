[فارسی](./overview.fa.md)

# InvoiceService Overview Spec

The existing invoice-CT/POS/receipt continuation for Samendaro and Nikplus must remain unchanged. A separate customer-opt-in Woo quotation-origin receipt flow is specified in [the cross-service contract](../../../docs/specs/woo-quotation-receipt-flow.md): it has no invoice CT or invoice reference and must reuse safe receipt/accounting primitives with explicit customer account mappings. This new flow is pending implementation.


## Scope
- Service: `InvoiceService`
- Default port: `5272`
- API prefix: `v1/api`

## Responsibilities
- Invoice and pre-invoice retrieval
- Purchase analysis reporting
- Invoice paging and ordering
- CT-based publishing of invoice approval integration events
- Authenticated POS payment initiation after invoice approval events; payment notice creation is deferred until the POS confirmation webhook succeeds
- Description-key routing controls whether the approved-invoice mechanism is disabled, receipt-only, POS-only, or POS plus the reserved future gateway/SMS path
- CT-based publishing of approved payment notice integration events after `RPA.ReceiptHeader` reaches the approved state
- SepidarDB-only application of approved payment notice accounting to the invoice customer detailed account balance

## Key Dependencies
- SepidarGateway
- Customer identity context
- Customer resolution for `Me/Invoices` uses the cache-backed `GET /v1/api/Customer/ByPhone/{phone}` contract.
- SQL Server Change Tracking for `SLS.Invoice`
- SQL Server Change Tracking for `RPA.ReceiptHeader`
- EventBus over RabbitMQ for invoice approval events
- EventBus over RabbitMQ for approved payment notice events
- Direct Sepidar SQL Server provider for idempotent `TRS.Receipt` and `TRS.ReceiptDraft` record creation when automatic receipt creation is enabled
- Identity-backed M2M calls to POS and a POS-only confirmation webhook protected by dedicated scopes
- Direct Sepidar SQL Server provider for idempotent `GNR.Party.CustomerRemaining` updates after approved payment notices

## Architecture Rule
- Keep handler-centric CQRS and Vertical Slice boundaries.
- Keep Domain/Application/Infrastructure separation clean.

## Approval-to-Accounting Flow
- SQL Server Change Tracking observes invoice changes and publishes `InvoiceApprovedIntegrationEvent` for the current approved row, including the invoice description.
- The consumer selects a mode only when a configured execution key occurs in the description. With no key, only invoice issuance remains active. Receipt-only creates an approved receipt directly; POS modes create a pending callback record, start the configured default POS/gateway targets, and defer receipt creation.
- A validated POS callback creates an approved `RPA.ReceiptHeader` and `RPA.ReceiptDraft` idempotently.
- When the customer opts in with `InvoiceApproval:SettleInvoiceRemainderAfterReceipt=true`, an approved invoice receipt is followed by an idempotent Sepidar party-account settlement linking the invoice debit (`DebitEntityType=1`) to the receipt credit (`CreditEntityType=23`), so the invoice remainder is updated without changing the existing receipt/POS/accounting ownership flow.
- Change Tracking observes the approved receipt and publishes `PaymentNoticeApprovedIntegrationEvent`.
- With `ServiceProvider:DefaultProvider=SepidarDB`, the accounting consumer resolves receipt -> invoice -> customer, subtracts invoice `NetPrice` from `GNR.Party.CustomerRemaining`, and records a per-receipt idempotency marker.

## Last Updated
- 2026-08-07
