using OrderService.Domain.Entities;

namespace OrderService.Infrastructure.SepidarDB.Models;

internal readonly record struct QuotationItemAmounts(
	decimal Price,
	decimal Discount,
	decimal Addition,
	decimal Tax,
	decimal Duty)
{
	public decimal NetPrice => Price - Discount + Addition + Tax + Duty;
}

internal static class QuotationPersistenceValues
{
	public static DateTime GetDocumentDate(DateTime localNow) => localNow.Date;

	public static QuotationItemAmounts GetAmounts(OrderItem item)
	{
		return new QuotationItemAmounts(
			Price: (decimal)(item.Quantity * item.Fee),
			Discount: (decimal)item.Discount,
			Addition: (decimal)(item.Addition ?? 0d),
			Tax: (decimal)(item.Tax ?? 0d),
			Duty: (decimal)(item.Duty ?? 0d));
	}
}
