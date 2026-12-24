namespace InvoiceService.Infrastructure.SepidarDB.Numbering;

internal readonly record struct SepidarVoucherNumbers(
	int Number,
	int ReferenceNumber,
	int DailyNumber);

/// <summary>
/// Keeps Sepidar business/document numbers separate from primary-key IDs.
/// The caller must read the relevant maxima and hold a transaction-scoped
/// application lock for the corresponding numbering scope before using these
/// helpers.
/// </summary>
internal static class SepidarDocumentNumbering
{
	public static int NextNumber(int currentMaximum)
		=> checked(Math.Max(currentMaximum, 0) + 1);

	public static SepidarVoucherNumbers NextVoucherNumbers(
		int currentNumberMaximum,
		int currentReferenceNumberMaximum,
		int currentDailyNumberMaximum)
		=> new(
			NextNumber(currentNumberMaximum),
			NextNumber(currentReferenceNumberMaximum),
			NextNumber(currentDailyNumberMaximum));
}
