using System.Linq;
using CatalogService.Application.Features.Products.Dtos;
using CatalogService.Domain.Entities;

namespace CatalogService.Application.Features.Products.Mappers;

internal static class ProductMapper
{
    public static ProductDto ToDto(Product product)
    {
        var priceDtos = product.Prices
            .Select(price => new ProductPriceDto(
                Value: price.Value,
                Currency: price.Currency,
                SaleType: price.SaleType,
                SaleTypeId: price.SaleTypeId,
                UnitId: price.UnitId))
            .OrderByDescending(price => price.Value)
            .ToArray();

        var mediaDtos = product.Media
            .Select(media => new ProductMediaDto(media.Url))
            .ToArray();

        return new ProductDto(
            Id: product.Id,
            Code: product.Code,
            Title: product.Title,
            IsActive: product.IsActive,
            Prices: priceDtos,
            Unit: product.UnitTitle,
            Stock: product.Stock,
            Weight: product.Weight,
            Volume: product.Volume,
            ConsumerFee: product.ConsumerFee,
            IsTaxExempt: product.IsTaxExempt,
            TaxRate: product.TaxRate,
            DutyRate: product.DutyRate,
            BrokerSellable: product.BrokerSellable,
            Media: mediaDtos,
            HasStockSourceValue: product.HasStockSourceValue);
    }
}
