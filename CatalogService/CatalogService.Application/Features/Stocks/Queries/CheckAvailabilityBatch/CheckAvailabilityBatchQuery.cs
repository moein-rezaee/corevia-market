using System.Collections.Generic;
using CatalogService.Application.Features.Stocks.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Stocks.Queries.CheckAvailabilityBatch;

public sealed record CheckAvailabilityBatchQuery(IReadOnlyCollection<CheckAvailabilityItem> Items) : IRequest<IReadOnlyCollection<StockAvailabilityDto>>;

public sealed record CheckAvailabilityItem(string ItemId, string? UnitId, decimal Quantity);
