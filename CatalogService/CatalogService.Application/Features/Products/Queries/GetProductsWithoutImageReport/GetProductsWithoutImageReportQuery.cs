using CatalogService.Application.Features.Products.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Products.Queries.GetProductsWithoutImageReport;

public sealed record GetProductsWithoutImageReportQuery : IRequest<IReadOnlyCollection<ProductWithoutImageRowDto>>;
