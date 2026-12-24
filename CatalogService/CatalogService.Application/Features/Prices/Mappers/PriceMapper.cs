using System.Collections.Generic;
using CatalogService.Application.Features.Prices.Dtos;
using CatalogService.Application.Features.Items.Dtos;
using CatalogService.Application.Features.SaleTypes.Mappers;
using CatalogService.Application.Features.Currencies.Mappers;
using CatalogService.Application.Features.Units.Mappers;
using CatalogService.Application.Features.Items.Mappers;
using CatalogService.Domain.Entities;

namespace CatalogService.Application.Features.Prices.Mappers;

public static class PriceMapper
{
    public static PriceDto ToDto(
        Price price,
        IReadOnlyDictionary<string, SaleType> saleTypes,
        IReadOnlyDictionary<string, Item> items,
        IReadOnlyDictionary<string, Currency> currencies,
        IReadOnlyDictionary<string, Unit> units)
    {
        var saleTypeDto = saleTypes.TryGetValue(price.SaleTypeId, out var saleType)
            ? SaleTypeMapper.ToDto(saleType)
            : null;

        ItemDto? itemDto = null;
        if (items.TryGetValue(price.ItemId, out var item))
        {
            itemDto = ItemMapper.ToDto(item, units);
        }

        var currencyDto = currencies.TryGetValue(price.CurrencyId, out var currency)
            ? CurrencyMapper.ToDto(currency)
            : null;

        var unitDto = units.TryGetValue(price.UnitId, out var unit)
            ? UnitMapper.ToDto(unit)
            : null;

        return new PriceDto(
            price.Id,
            saleTypeDto,
            itemDto,
            price.TracingId,
            currencyDto,
            unitDto,
            price.Fee,
            price.CustomerCategoryId,
            price.CanChangeInvoiceFee,
            price.CanChangeInvoiceDiscount,
            price.UpperMargin,
            price.LowerMargin,
            price.AdditionRate);
    }
}
