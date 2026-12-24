using BusinessIdExtension.Core;
using Corevia.Kit.CT.Abstractions;
using EventBus.Abstractions;
using InvoiceService.Contracts.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core.EntityNames;

namespace InvoiceService.Infrastructure.CT;

internal sealed class PaymentNoticeApprovalCTHandler(
    IEventBus eventBus,
    IOptions<InvoiceApprovalOptions> options,
    ILogger<PaymentNoticeApprovalCTHandler> logger) : IChangeTrackingChangeHandler
{
    private const string ReceiptGuidPrefix = "corevia-invoice-receipt-";
    private readonly IEventBus _eventBus = eventBus;
    private readonly InvoiceApprovalOptions _options = options.Value;
    private readonly ILogger<PaymentNoticeApprovalCTHandler> _logger = logger;

    public string EntityType => "ApprovedReceipt";

    public async Task<int> HandleChangesAsync(IReadOnlyCollection<ChangeTrackingChange> changes, CancellationToken cancellationToken = default)
    {
        var processed = 0;
        var approvedState = _options.ReceiptApprovedStateRef > 0 ? _options.ReceiptApprovedStateRef : 2;
        foreach (var change in changes)
        {
            if (cancellationToken.IsCancellationRequested) break;
            try
            {
                var currentState = GetInt(change.Data, "State");
                if (!currentState.HasValue || currentState.Value != approvedState) continue;

                // Only receipts created by the Corevia invoice flow carry the
                // deterministic receipt Guid. Native Sepidar receipts do not
                // belong to this workflow; publishing them produces an event
                // with no invoice link and causes an unresolvable retry loop.
                var invoiceId = TryResolveInvoiceId(GetString(change.Data, "Guid"));
                if (invoiceId is null) continue;

                await _eventBus.PublishAsync(BuildEvent(change, approvedState, invoiceId), cancellationToken);
                processed++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process approved payment notice CT change for EntityId {EntityId}", change.EntityId);
                throw;
            }
        }
        return processed;
    }

    private PaymentNoticeApprovedIntegrationEvent BuildEvent(
        ChangeTrackingChange change,
        int approvedState,
        string invoiceId)
    {
        return new PaymentNoticeApprovedIntegrationEvent
        {
            ReceiptId = BusinessIdGenerator.ToBusinessId("sepidar", SepidarEntityNames.Receipt, Convert.ToInt32(change.EntityId)),
            InvoiceId = invoiceId,
            Number = GetInt(change.Data, "Number"),
            Date = GetDateTime(change.Data, "Date"),
            ApprovedStatusCode = approvedState,
            TotalAmount = GetDecimal(change.Data, "TotalAmount") ?? 0,
            ReceiptAmount = GetDecimal(change.Data, "ReceiptAmount") ?? 0,
            Description = GetString(change.Data, "Description")
        };
    }

    private static string? TryResolveInvoiceId(string? receiptGuid)
    {
        if (string.IsNullOrWhiteSpace(receiptGuid) || !receiptGuid.StartsWith(ReceiptGuidPrefix, StringComparison.OrdinalIgnoreCase)) return null;
        var raw = receiptGuid[ReceiptGuidPrefix.Length..];
        return int.TryParse(raw, out var id) && id > 0 ? BusinessIdGenerator.ToBusinessId("sepidar", SepidarEntityNames.Invoice, id) : null;
    }
    private static string? GetString(Dictionary<string, object?> data, string key)
        => data.TryGetValue(key, out var value) && value is not null ? Convert.ToString(value) : null;
    private static int? GetInt(Dictionary<string, object?> data, string key)
        => data.TryGetValue(key, out var value) && value is not null ? Convert.ToInt32(value) : null;
    private static decimal? GetDecimal(Dictionary<string, object?> data, string key)
        => data.TryGetValue(key, out var value) && value is not null ? Convert.ToDecimal(value) : null;
    private static DateTime? GetDateTime(Dictionary<string, object?> data, string key)
        => data.TryGetValue(key, out var value) && value is not null ? Convert.ToDateTime(value) : null;
}
