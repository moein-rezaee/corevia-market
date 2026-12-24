namespace InvoiceService.Infrastructure.Events;

public sealed class PosPaymentCallbackOptions
{
	public const string SectionName = "PosPaymentCallback";

	public int PendingTtlMinutes { get; set; } = 30;
	public int CompletedTtlMinutes { get; set; } = 1440;
	public int StartRetryCount { get; set; } = 3;
	public int StartRetryDelaySeconds { get; set; } = 20;
}
