namespace InvoiceService.Api.Contracts.PosPayments;

public sealed class PosPurchaseCallbackResult
{
	public bool IsSuccessful { get; init; }
	public string? ResponseCode { get; init; }
	public string? ResponseDescription { get; init; }
	public string? RetrievalReferenceNumber { get; init; }
	public string? TraceNumber { get; init; }
	public string? ApprovedAmount { get; init; }
	public string? MaskedCardNumber { get; init; }
}
