using BusinessIdExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace CatalogService.Infrastructure.Sepidar.Helpers;

internal static class SepidarBusinessId
{
    private const string ProviderName = "sepidar";

    public static string Item(int providerId) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Item, providerId);
    public static string Unit(int providerId) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Unit, providerId);
    public static string Price(int providerId) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Price, providerId);
    public static string Currency(int providerId) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Currency, providerId);
    public static string SaleType(int providerId) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.SaleType, providerId);
    public static string Stock(int providerId) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Stock, providerId);
    public static string Tracing(int providerId) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Tracing, providerId);
    public static string CustomerCategory(int providerId) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Category, providerId);
}
