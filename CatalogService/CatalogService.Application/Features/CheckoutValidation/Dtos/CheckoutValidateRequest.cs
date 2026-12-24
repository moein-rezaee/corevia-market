namespace CatalogService.Application.Features.CheckoutValidation.Dtos;

public sealed class CheckoutValidateRequest
{
    public List<CheckoutValidateItemRequest> Items { get; set; } = new();
}

public sealed class CheckoutValidateItemRequest
{
    public Guid ItemId { get; set; }
    public int RequestedQty { get; set; }
    public string? SaleTypeId { get; set; }
    public string? UnitId { get; set; }
}
