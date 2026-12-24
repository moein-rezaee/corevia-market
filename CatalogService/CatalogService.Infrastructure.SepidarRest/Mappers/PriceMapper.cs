using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.Sepidar.Helpers;
using CatalogService.Infrastructure.Sepidar.Models;

namespace CatalogService.Infrastructure.Sepidar.Mappers;

internal static class PriceMapper
{
    public static Price ToDomain(SepidarPriceResponse response)
        => new()
        {
            Id = SepidarBusinessId.Price(response.PriceNoteItemID),
            SaleTypeId = SepidarBusinessId.SaleType(response.SaleTypeRef),
            ItemId = SepidarBusinessId.Item(response.ItemRef),
            TracingId = response.TracingRef.HasValue ? SepidarBusinessId.Tracing(response.TracingRef.Value) : null,
            CurrencyId = SepidarBusinessId.Currency(response.CurrencyRef),
            UnitId = SepidarBusinessId.Unit(response.UnitRef),
            Fee = response.Fee,
            CustomerCategoryId = response.CustomerGroupingRef.HasValue ? SepidarBusinessId.CustomerCategory(response.CustomerGroupingRef.Value) : null,
            CanChangeInvoiceFee = response.CanChangeInvoiceFee,
            CanChangeInvoiceDiscount = response.CanChangeInvoiceDiscount,
            UpperMargin = response.UpperMargin,
            LowerMargin = response.LowerMargin,
            AdditionRate = response.AdditionRate
        };
}
