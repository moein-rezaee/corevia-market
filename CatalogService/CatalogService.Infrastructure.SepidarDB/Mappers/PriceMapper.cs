using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.SepidarDB.Helpers;
using CatalogService.Infrastructure.SepidarDB.Models;

namespace CatalogService.Infrastructure.SepidarDB.Mappers;

internal static class PriceMapper
{
	public static Price ToDomain(PriceNoteItemEntity entity)
	{
		return new Price
		{
			Id = SepidarBusinessId.Price(entity.PriceNoteItemId),
			SaleTypeId = SepidarBusinessId.SaleType(entity.SaleTypeRef),
			ItemId = SepidarBusinessId.Item(entity.ItemRef),
			TracingId = entity.TracingRef.HasValue ? SepidarBusinessId.Tracing(entity.TracingRef.Value) : null,
			CurrencyId = entity.CurrencyRef.HasValue
				? SepidarBusinessId.Currency(entity.CurrencyRef.Value)
				: string.Empty,
			UnitId = SepidarBusinessId.Unit(entity.UnitRef),
			Fee = entity.Fee,
			CustomerCategoryId = entity.CustomerGroupingRef.HasValue
				? SepidarBusinessId.Category(entity.CustomerGroupingRef.Value)
				: null,
			CanChangeInvoiceFee = entity.CanChangeInvoiceFee,
			CanChangeInvoiceDiscount = entity.CanChangeInvoiceDiscount,
			UpperMargin = entity.UpperMargin,
			LowerMargin = entity.LowerMargin,
			AdditionRate = entity.AdditionRate
		};
	}

	public static IReadOnlyCollection<Price> ToDomain(IEnumerable<PriceNoteItemEntity> entities)
	{
		return entities.Select(ToDomain).ToArray();
	}
}
