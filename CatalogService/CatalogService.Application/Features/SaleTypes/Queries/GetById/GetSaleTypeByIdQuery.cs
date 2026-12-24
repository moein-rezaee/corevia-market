using CatalogService.Application.Features.SaleTypes.Dtos;
using MediatR;

namespace CatalogService.Application.Features.SaleTypes.Queries.GetById;

public sealed record GetSaleTypeByIdQuery(string Id) : IRequest<SaleTypeDto?>;
