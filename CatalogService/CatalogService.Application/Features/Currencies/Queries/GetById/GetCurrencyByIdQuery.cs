using CatalogService.Application.Features.Currencies.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Currencies.Queries.GetById;

public sealed record GetCurrencyByIdQuery(string Id) : IRequest<CurrencyDto?>;
