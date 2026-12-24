namespace BasketService.Application.Options.Common;

public sealed class DeliveryMethodsOptions
{
    public Dictionary<string, DeliveryMethodMetadata> Methods { get; set; } = new();
}

public sealed class DeliveryMethodMetadata
{
    public decimal BaseCost { get; set; }
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
