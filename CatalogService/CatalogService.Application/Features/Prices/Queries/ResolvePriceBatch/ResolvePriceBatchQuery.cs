using System.Collections.Generic;
using CatalogService.Application.Features.Prices.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Prices.Queries.ResolvePriceBatch;

public sealed record ResolvePriceBatchQuery(IReadOnlyCollection<ResolvePriceItem> Items) : IRequest<IReadOnlyCollection<ResolvedPriceDto>>;

public sealed record ResolvePriceItem(string SaleTypeId, string ItemId, string? UnitId);
