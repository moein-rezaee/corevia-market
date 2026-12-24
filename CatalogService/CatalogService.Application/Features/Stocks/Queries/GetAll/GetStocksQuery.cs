using CatalogService.Application.Features.Stocks.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Stocks.Queries.GetAll;

public sealed record GetStocksQuery() : IRequest<IReadOnlyCollection<StockDto>>;
