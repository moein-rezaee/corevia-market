namespace CatalogService.Application.Features.Products.Dtos;

public sealed record ProductWithoutImageRowDto(
    string Title,
    string Code,
    decimal Stock,
    int ImageCount);
