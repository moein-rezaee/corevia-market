using CatalogService.Application.Features.Products.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Products.Queries.GetProductById;

public sealed record GetProductByIdQuery(string Id, string? StockId, bool ApplyCurrentFiscalYear = false) : IRequest<ProductDto?>;
