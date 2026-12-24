using CatalogService.Application.Features.SaleTypes.Dtos;
using MediatR;

namespace CatalogService.Application.Features.SaleTypes.Queries.GetAll;

public sealed record GetSaleTypesQuery() : IRequest<IReadOnlyCollection<SaleTypeDto>>;
