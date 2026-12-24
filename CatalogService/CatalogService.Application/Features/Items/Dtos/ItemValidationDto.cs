namespace CatalogService.Application.Features.Items.Dtos;

/// <summary>
/// Validation result for an item ID.
/// </summary>
public sealed record ItemValidationDto(string ItemId, bool Exists, string? Title = null);