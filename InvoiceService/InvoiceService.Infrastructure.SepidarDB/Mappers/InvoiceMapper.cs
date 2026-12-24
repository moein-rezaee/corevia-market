using InvoiceService.Domain.Entities;
using InvoiceService.Infrastructure.SepidarDB.Helpers;
using InvoiceService.Infrastructure.SepidarDB.Models;

namespace InvoiceService.Infrastructure.SepidarDB.Mappers;

internal static class InvoiceMapper
{
	public static Invoice ToDomain(InvoiceEntity entity)
	{
		var items = entity.Items
		    .Select(i => ToInvoiceItem(i))
		    .ToArray();

		return new Invoice
		{
			Id = SepidarBusinessId.Invoice(entity.InvoiceId),
			Number = entity.Number,
			Description = entity.Description,
			Date = entity.Date,
			QuotationId = entity.QuotationRef.HasValue ? SepidarBusinessId.Quotation(entity.QuotationRef.Value) : null,
			OrderId = entity.OrderRef.HasValue ? SepidarBusinessId.Order(entity.OrderRef.Value) : null,
			CustomerId = entity.CustomerRef.HasValue ? SepidarBusinessId.Customer(entity.CustomerRef.Value) : null,
			CurrencyId = entity.CurrencyRef.HasValue ? SepidarBusinessId.Currency(entity.CurrencyRef.Value) : null,
			Rate = entity.Rate,
			SaleTypeId = entity.SaleTypeRef.HasValue ? SepidarBusinessId.SaleType(entity.SaleTypeRef.Value) : null,
			AddressId = entity.AddressRef.HasValue ? SepidarBusinessId.Address(entity.AddressRef.Value) : null,
			Price = entity.Price,
			Tax = entity.Tax,
			Duty = entity.Duty,
			Discount = entity.Discount,
			Addition = entity.Addition,
			NetPrice = entity.NetPrice,
			IsPaid = false, // Will be computed based on receipts
			StatusCode = entity.StateRef ?? 0,
			Items = items
		};
	}

	public static IReadOnlyCollection<Invoice> ToDomain(IEnumerable<InvoiceEntity> entities)
	{
		return entities.Select(ToDomain).ToArray();
	}

	private static InvoiceItem ToInvoiceItem(InvoiceItemEntity entity)
	{
		return new InvoiceItem
		{
			Id = SepidarBusinessId.InvoiceItem(entity.InvoiceItemId),
			ItemId = entity.ItemRef.HasValue ? SepidarBusinessId.Item(entity.ItemRef.Value) : null,
			ItemTitle = entity.ItemTitle,
			TracingId = entity.TracingRef.HasValue ? SepidarBusinessId.Tracing(entity.TracingRef.Value) : null,
			StockId = entity.StockRef.HasValue ? SepidarBusinessId.Stock(entity.StockRef.Value) : null,
			Quantity = entity.Quantity ?? 0,
			SecondaryQuantity = entity.SecondaryQuantity,
			Fee = entity.Fee ?? 0,
			Price = entity.Price ?? 0,
			Discount = entity.Discount ?? 0,
			Tax = entity.Tax,
			Duty = entity.Duty,
			Addition = entity.Addition,
			NetPrice = entity.NetPrice ?? 0,
			DiscountInvoiceItemRef = entity.DiscountInvoiceItemRef,
			ProductPackRef = entity.ProductPackRef
		};
	}
}
