using CatalogService.Domain.Entities;

namespace CatalogService.Application.Features.SaleTypes.Dtos;

public sealed record SaleTypeDto(string Id, string Title, SaleTypeMarket Market, bool IsAvailable);
