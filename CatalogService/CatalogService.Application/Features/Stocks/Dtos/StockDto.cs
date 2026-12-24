namespace CatalogService.Application.Features.Stocks.Dtos;

public sealed record StockDto(string Id, int Code, string Title, bool IsActive);
