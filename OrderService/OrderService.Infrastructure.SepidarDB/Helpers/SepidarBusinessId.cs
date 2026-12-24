using BusinessIdExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace OrderService.Infrastructure.SepidarDB.Helpers;

/// <summary>
/// Helper class for generating business IDs for Sepidar entities
/// Uses the shared BusinessId extension with consistent provider name and entity names
/// </summary>
internal static class SepidarBusinessId
{
	private const string ProviderName = "sepidar";

	public static string Quotation(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Quotation, id);
	public static string QuotationItem(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.QuotationItem, id);
	public static string Customer(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Customer, id);
	public static string Currency(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Currency, id);
	public static string SaleType(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.SaleType, id);
	public static string Address(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Address, id);
	public static string Item(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Item, id);
	public static string Tracing(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Tracing, id);
	public static string Stock(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Stock, id);
}
