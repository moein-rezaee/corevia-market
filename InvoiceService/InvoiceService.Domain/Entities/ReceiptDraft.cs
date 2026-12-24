namespace InvoiceService.Domain.Entities;

public sealed class ReceiptDraft
{
    public DateTime Date { get; set; }
    public string? Description { get; set; }
    public string Number { get; set; } = string.Empty;
    public string BankAccountId { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
