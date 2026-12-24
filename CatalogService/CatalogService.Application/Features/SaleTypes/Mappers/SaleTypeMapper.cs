using CatalogService.Application.Features.SaleTypes.Dtos;
using CatalogService.Domain.Entities;

namespace CatalogService.Application.Features.SaleTypes.Mappers;

public static class SaleTypeMapper
{
    public static SaleTypeDto ToDto(SaleType saleType)
    {
        return new SaleTypeDto(saleType.Id, saleType.Title, saleType.Market, saleType.IsAvailable);
    }
}
