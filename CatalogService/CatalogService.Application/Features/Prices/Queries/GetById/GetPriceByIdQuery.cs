using CatalogService.Application.Features.Prices.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Prices.Queries.GetById;

public sealed record GetPriceByIdQuery(string Id) : IRequest<PriceDto?>;
