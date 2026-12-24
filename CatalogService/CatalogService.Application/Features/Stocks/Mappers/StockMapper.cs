using CatalogService.Application.Features.Stocks.Dtos;
using CatalogService.Domain.Entities;

namespace CatalogService.Application.Features.Stocks.Mappers;

public static class StockMapper
{
    public static StockDto ToDto(Stock stock)
    {
        return new StockDto(stock.Id, stock.Code, stock.Title, stock.IsActive);
    }
}
