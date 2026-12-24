using CatalogService.Application.Features.Defaults.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Defaults.Queries.GetDefaults;

/// <summary>
/// Query to retrieve default Currency, Stock, and SaleType IDs.
/// </summary>
public sealed record GetDefaultsQuery() : IRequest<DefaultsDto>;
