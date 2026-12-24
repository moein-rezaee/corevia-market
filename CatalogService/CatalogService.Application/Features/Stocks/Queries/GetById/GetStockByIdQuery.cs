using CatalogService.Application.Features.Stocks.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Stocks.Queries.GetById;

public sealed record GetStockByIdQuery(string Id) : IRequest<StockDto?>;
