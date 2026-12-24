namespace DidarSyncService.Infrastructure.Didar.Models;

internal sealed class DidarOrderDto
{
    public string Id { get; set; } = string.Empty;
    public string? DealId { get; set; }
    public string? InvoiceId { get; set; }
    public string? OrderNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DidarOrderCustomerDto Customer { get; set; } = new();
    public DidarOrderAddressDto? BillingAddress { get; set; }
    public string Currency { get; set; } = "IRR";
    public decimal TotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public IReadOnlyList<DidarOrderLineDto> Items { get; set; } = Array.Empty<DidarOrderLineDto>();
    public string? RawPayload { get; set; }
}

internal sealed class DidarOrderCustomerDto
{
    public string? Id { get; set; }
    public string? FullName { get; set; }
    public string? Mobile { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
}

internal sealed class DidarOrderAddressDto
{
    public string? Province { get; set; }
    public string? City { get; set; }
    public string? AddressLine { get; set; }
    public string? PostalCode { get; set; }
}

internal sealed class DidarOrderLineDto
{
    public string? DidarProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string? Title { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
}
