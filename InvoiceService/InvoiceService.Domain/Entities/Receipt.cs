namespace InvoiceService.Domain.Entities;

public sealed class Receipt
{
    public string Id { get; set; } = string.Empty;
    public string? CustomerId { get; set; }
    public string? CurrencyId { get; set; }
    public string? IdempotencyKey { get; set; }
    public DateTime Date { get; set; }
    public string? Description { get; set; }
    public double Discount { get; set; }
    public string InvoiceId { get; set; } = string.Empty;
    public int? PosRef { get; set; }
    public bool IssueApprovedOnCreate { get; set; }
    public bool SettleInvoiceRemainder { get; set; }
    public int ReceiptStateRef { get; set; }
    public IReadOnlyCollection<ReceiptDraft> Drafts { get; set; } = [];
}
