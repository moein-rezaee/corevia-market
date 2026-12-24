using CatalogService.Application.Features.Products.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Products.Queries.GetProductByCode;

public sealed record GetProductByCodeQuery(string Code, string? StockId, bool ApplyCurrentFiscalYear = false) : IRequest<ProductDto?>;
