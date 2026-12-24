using CatalogService.Application.Features.Currencies.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Currencies.Queries.GetAll;

public sealed record GetCurrenciesQuery() : IRequest<IReadOnlyCollection<CurrencyDto>>;
