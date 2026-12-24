using BusinessIdExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace InvoiceService.Infrastructure.SepidarDB.Helpers;

internal static class SepidarBusinessId
{
	private const string ProviderName = "sepidar";

	public static string Invoice(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Invoice, id);
	public static string InvoiceItem(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.InvoiceItem, id);
	public static string Receipt(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Receipt, id);
	public static string Quotation(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Quotation, id);
	public static string Order(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Order, id);
	public static string Customer(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Customer, id);
	public static string Currency(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Currency, id);
	public static string SaleType(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.SaleType, id);
	public static string Address(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Address, id);
	public static string Item(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Item, id);
	public static string Tracing(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Tracing, id);
	public static string Stock(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Stock, id);
	public static string BankAccount(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.BankAccount, id);
}
