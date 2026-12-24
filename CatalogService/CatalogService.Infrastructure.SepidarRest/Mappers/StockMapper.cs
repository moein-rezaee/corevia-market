using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.Sepidar.Helpers;
using CatalogService.Infrastructure.Sepidar.Models;

namespace CatalogService.Infrastructure.Sepidar.Mappers;

internal static class StockMapper
{
    public static Stock ToDomain(SepidarStockResponse response)
        => new()
        {
            Id = SepidarBusinessId.Stock(response.StockID),
            Code = response.Code,
            Title = response.Title,
            IsActive = response.IsActive
        };
}
