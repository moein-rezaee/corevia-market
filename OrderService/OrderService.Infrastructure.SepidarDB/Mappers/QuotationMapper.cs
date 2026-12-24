using OrderService.Domain.Entities;
using OrderService.Infrastructure.SepidarDB.Helpers;
using OrderService.Infrastructure.SepidarDB.Models;

namespace OrderService.Infrastructure.SepidarDB.Mappers;

/// <summary>
/// Maps Sepidar database entities to domain entities
/// </summary>
internal static class QuotationMapper
{
	public static Order ToDomain(QuotationEntity entity)
	{
		return new Order
		{
			Id = SepidarBusinessId.Quotation(entity.QuotationId),
			UserId = string.Empty, // Not available in Sepidar
			Status = MapStatus(entity.Closed),
			Number = entity.Number,
			Date = entity.Date,
			Closed = entity.Closed,
			CurrencyId = entity.CurrencyRef > 0
		        ? SepidarBusinessId.Currency(entity.CurrencyRef)
		        : null,
			CustomerId = entity.CustomerPartyRef > 0
		        ? SepidarBusinessId.Customer(entity.CustomerPartyRef)
		        : null,
			AddressId = entity.PartyAddressRef.HasValue && entity.PartyAddressRef > 0
		        ? SepidarBusinessId.Address(entity.PartyAddressRef.Value)
		        : null,
			SaleTypeId = entity.SaleTypeRef > 0
		        ? SepidarBusinessId.SaleType(entity.SaleTypeRef)
		        : null,
			DiscountOnCustomer = (double?)entity.Discount,
			Price = (double)entity.Price,
			Discount = (double?)entity.Discount,
			Tax = (double?)entity.Tax,
			Duty = (double?)entity.Duty,
			Addition = (double?)entity.Addition,
			NetPrice = (double)entity.NetPriceInBaseCurrency,
			// Roadmap Feature 4: was unconditionally null because
			// QuotationEntity had no Description column mapped at all until
			// this change - nothing to reflect back before now.
			// SLS.Quotation has no header description column; it is read back from
			// the first quotation line when the items are loaded.
			Description = entity.Description ?? QuotationHeaderDescription.FromFirstItem(entity.Items),
			ExpirationDate = entity.ExpirationDate,
			Items = entity.Items?.Select(ItemToDomain).ToArray() ?? Array.Empty<OrderItem>()
		};
	}

	public static IReadOnlyCollection<Order> ToDomain(IEnumerable<QuotationEntity> entities)
	{
		return entities.Select(ToDomain).ToArray();
	}

	public static OrderItem ItemToDomain(QuotationItemEntity entity)
	{
		return new OrderItem
		{
			Id = SepidarBusinessId.QuotationItem(entity.QuotationItemId),
			ItemId = entity.ItemRef > 0
		        ? SepidarBusinessId.Item(entity.ItemRef)
		        : null,
			ItemTitle = null,
			TracingId = entity.TracingRef.HasValue && entity.TracingRef > 0
		        ? SepidarBusinessId.Tracing(entity.TracingRef.Value)
		        : null,
			StockId = entity.StockRef.HasValue && entity.StockRef > 0
		        ? SepidarBusinessId.Stock(entity.StockRef.Value)
		        : null,
			Quantity = (double)entity.Quantity,
			SecondaryQuantity = (double?)entity.SecondaryQuantity,
			Fee = (double)entity.Fee,
			Price = (double)entity.Price,
			Discount = (double)entity.Discount,
			Tax = (double?)entity.Tax,
			Duty = (double?)entity.Duty,
			Addition = (double?)entity.Addition,
			NetPrice = (double)entity.NetPriceInBaseCurrency,
			DiscountParentRef = entity.DiscountQuotationItemRef,
			RowId = entity.RowId
		};
	}

	private static OrderStatus MapStatus(bool closed)
	{
		// Map Sepidar status to domain status
		return closed ? OrderStatus.Confirmed : OrderStatus.Draft;
	}
}
