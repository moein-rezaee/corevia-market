namespace CatalogService.Application.Common.Configuration;

public sealed class CheckoutValidationOptions
{
    public const string SectionName = "CheckoutValidation";

    /// <summary>
    /// Maximum duration of the provider-authoritative validation attempt before
    /// checkout falls back to the bounded last-known-good Catalog snapshot.
    /// </summary>
    public int LiveTimeoutSeconds { get; set; } = 2;
}
