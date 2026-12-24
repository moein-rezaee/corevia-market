namespace InvoiceService.Domain.Policies;

/// <summary>
/// Sepidar business document dates are calendar dates. Audit fields such as
/// CreationDate and LastModificationDate remain timestamps and must not use
/// this policy.
/// </summary>
public static class SepidarDocumentDatePolicy
{
	public static DateTime Normalize(DateTime value)
		=> (value == default ? DateTime.Now : value).Date;
}
