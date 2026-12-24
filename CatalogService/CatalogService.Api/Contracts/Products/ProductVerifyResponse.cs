namespace CatalogService.Api.Contracts.Products;

public sealed record ProductVerifyResponse(
    string Sku,
    bool Exists,
    bool Active,
    decimal Stock,
    string? ProductId,
    string? Title);
