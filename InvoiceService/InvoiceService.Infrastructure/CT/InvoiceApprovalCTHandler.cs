using BusinessIdExtension.Core;
using Corevia.Kit.CT.Abstractions;
using EventBus.Abstractions;
using InvoiceService.Contracts.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core.EntityNames;

namespace InvoiceService.Infrastructure.CT;

internal sealed class InvoiceApprovalCTHandler(
    IEventBus eventBus,
    IOptions<InvoiceApprovalOptions> options,
    ILogger<InvoiceApprovalCTHandler> logger) : IChangeTrackingChangeHandler
{
    private readonly IEventBus _eventBus = eventBus;
    private readonly InvoiceApprovalOptions _options = options.Value;
    private readonly ILogger<InvoiceApprovalCTHandler> _logger = logger;

    public string EntityType => "Invoice";

    public async Task<int> HandleChangesAsync(
        IReadOnlyCollection<ChangeTrackingChange> changes,
        CancellationToken cancellationToken = default)
    {
        var processed = 0;
        var approvedStates = ResolveApprovedStates();
        foreach (var change in changes)
        {
            if (cancellationToken.IsCancellationRequested) break;
            try
            {
                var currentState = GetInt(change.Data, "StateRef", "State");
                if (!currentState.HasValue || !approvedStates.Contains(currentState.Value)) continue;
                // CT intentionally exposes only the current row. The legacy
                // event field remains zero for compatibility; no before image
                // or transition comparison is part of this integration.
                var evt = BuildEvent(change, currentState.Value);
                if (!await _eventBus.PublishAsync(evt, cancellationToken))
                    throw new InvalidOperationException($"Could not durably publish invoice approval event for {change.EntityId}.");
                processed++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process Invoice approval CT change for EntityId {EntityId}", change.EntityId);
                throw;
            }
        }
        return processed;
    }

    private InvoiceApprovedIntegrationEvent BuildEvent(ChangeTrackingChange change, int approvedState)
        => new()
        {
            InvoiceId = BusinessIdGenerator.ToBusinessId("sepidar", SepidarEntityNames.Invoice, Convert.ToInt32(change.EntityId)),
            Number = GetInt(change.Data, "Number"),
            Description = GetString(change.Data, "Description"),
            Date = GetDateTime(change.Data, "Date"),
            CustomerId = ToBusinessId(SepidarEntityNames.Customer, GetInt(change.Data, "CustomerRef", "CustomerPartyRef")),
            OrderId = ToBusinessId(SepidarEntityNames.Order, GetInt(change.Data, "OrderRef")),
            PreviousStatusCode = 0,
            ApprovedStatusCode = approvedState,
            NetPrice = GetDecimal(change.Data, "NetPrice") ?? 0
        };

    private HashSet<int> ResolveApprovedStates()
    {
        var configured = _options.ApprovedStateRefs.Where(state => state > 0).ToArray();
        return configured.Length == 0 ? [2] : new HashSet<int>(configured);
    }

    private static string? ToBusinessId(string entityName, int? providerId)
        => providerId.HasValue ? BusinessIdGenerator.ToBusinessId("sepidar", entityName, providerId.Value) : null;
    private static int? GetInt(Dictionary<string, object?> data, params string[] keys)
    {
        foreach (var key in keys)
            if (data.TryGetValue(key, out var value) && value is not null) return Convert.ToInt32(value);
        return null;
    }
    private static decimal? GetDecimal(Dictionary<string, object?> data, string key)
        => data.TryGetValue(key, out var value) && value is not null ? Convert.ToDecimal(value) : null;
    private static DateTime? GetDateTime(Dictionary<string, object?> data, string key)
        => data.TryGetValue(key, out var value) && value is not null ? Convert.ToDateTime(value) : null;
    private static string? GetString(Dictionary<string, object?> data, string key)
        => data.TryGetValue(key, out var value) ? Convert.ToString(value) : null;
}
