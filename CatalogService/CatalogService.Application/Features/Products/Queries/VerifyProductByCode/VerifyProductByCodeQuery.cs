using MediatR;

namespace CatalogService.Application.Features.Products.Queries.VerifyProductByCode;

public sealed record VerifyProductByCodeQuery(string Code, string? StockId, bool ApplyCurrentFiscalYear = false) : IRequest<ProductVerifyResult?>;

public sealed record ProductVerifyResult(
    string Code,
    bool Active,
    decimal Stock,
    string? ProductId,
    string? Title);
