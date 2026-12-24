using BusinessIdExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace CatalogService.Infrastructure.SepidarDB.Helpers;

internal static class SepidarBusinessId
{
	private const string ProviderName = "sepidar";

	public static string Unit(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Unit, id);
	public static string Currency(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Currency, id);
	public static string Stock(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Stock, id);
	public static string SaleType(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.SaleType, id);
	public static string Item(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Item, id);
	public static string Price(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Price, id);
	public static string Category(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Category, id);
	public static string Tracing(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Tracing, id);
}
