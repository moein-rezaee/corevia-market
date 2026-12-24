using System.Collections.Immutable;
using ProviderPolicyExtension.Abstractions;
using ProviderPolicyExtension.Core.EntityNames;

namespace ProviderPolicyExtension.Core;

internal sealed class ProviderPolicyService : IProviderPolicy
{
    private readonly ImmutableDictionary<string, ImmutableHashSet<string>> _map;

    public ProviderPolicyService()
    {
        _map = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
        {
            [ProviderNames.Sepidar] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                SepidarEntityNames.Quotation,
                SepidarEntityNames.QuotationItem,
                SepidarEntityNames.Currency,
                SepidarEntityNames.Customer,
                SepidarEntityNames.Address,
                SepidarEntityNames.SaleType,
                SepidarEntityNames.Item,
                SepidarEntityNames.Tracing,
                SepidarEntityNames.Stock,
                SepidarEntityNames.Category,
                SepidarEntityNames.Unit,
                SepidarEntityNames.Price,
                SepidarEntityNames.Country,
                SepidarEntityNames.Province,
                SepidarEntityNames.City,
                SepidarEntityNames.Phone,
                SepidarEntityNames.Invoice,
                SepidarEntityNames.InvoiceItem,
                SepidarEntityNames.Receipt,
                SepidarEntityNames.BankAccount
            }
        }.ToImmutableDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.ToImmutableHashSet(StringComparer.OrdinalIgnoreCase),
            StringComparer.OrdinalIgnoreCase);
    }

    public void EnsureProvider(string providerName)
    {
        if (!_map.ContainsKey(providerName))
        {
            throw new InvalidOperationException($"Unknown provider '{providerName}'.");
        }
    }

    public void EnsureEntity(string providerName, string entityName)
    {
        EnsureProvider(providerName);
        var entities = _map[providerName];
        if (!entities.Contains(entityName))
        {
            throw new InvalidOperationException($"Unknown entity '{entityName}' for provider '{providerName}'.");
        }
    }
}
