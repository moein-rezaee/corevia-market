namespace DidarSyncService.Domain.Ports;

public sealed class DidarOrderSyncInput
{
    public string DidarOrderId { get; set; } = string.Empty;
    public string? DidarDealId { get; set; }
    public string? DidarInvoiceId { get; set; }
    public string? OrderNumber { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public DidarOrderCustomerInput Customer { get; set; } = new();
    public DidarOrderAddressInput? BillingAddress { get; set; }
    public string Currency { get; set; } = "IRR";
    public decimal TotalAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public IReadOnlyList<DidarOrderLineInput> Items { get; set; } = Array.Empty<DidarOrderLineInput>();
    public string? RawPayload { get; set; }
}

public sealed class DidarOrderCustomerInput
{
    public string? DidarCustomerId { get; set; }
    public string? FullName { get; set; }
    public string? Mobile { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
}

public sealed class DidarOrderAddressInput
{
    public string? Province { get; set; }
    public string? City { get; set; }
    public string? AddressLine { get; set; }
    public string? PostalCode { get; set; }
}

public sealed class DidarOrderLineInput
{
    public string? DidarProductId { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string? Title { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal TaxAmount { get; set; }
}
