using OrderService.Infrastructure.SepidarDB.Models;

namespace OrderService.Infrastructure.SepidarDB.Helpers;

/// <summary>
/// Sepidar's SLS.Quotation has no header description column (verified on the
/// ItPaj production database: only SLS.QuotationItem carries Description, as
/// nvarchar(255)). The pre-invoice description - including the machine-readable
/// GATEWAY / PAYMENT_CAPTURED / TRANSACTION_ID markers - is therefore persisted
/// on the first quotation line (lowest RowId). A quotation always has at least
/// one line, so the header text always has a place to live. Markers are written
/// first so they are never lost when the line text is truncated.
/// </summary>
internal static class QuotationHeaderDescription
{
	public const int MaxLength = 255;
	private const string Separator = " | ";

	/// <summary>
	/// Value to persist on the first line: the header description, followed by
	/// the line's own description when it has one, bounded to the column width.
	/// </summary>
	public static string? ComposeFirstItem(string? headerDescription, string? itemDescription)
	{
		var header = headerDescription?.Trim();
		var item = itemDescription?.Trim();

		if (string.IsNullOrEmpty(header))
		{
			return string.IsNullOrEmpty(item) ? itemDescription : item;
		}

		var composed = string.IsNullOrEmpty(item) ? header : header + Separator + item;
		return composed.Length > MaxLength ? composed[..MaxLength] : composed;
	}

	/// <summary>
	/// The header description as stored: the description of the first line.
	/// </summary>
	public static string? FromFirstItem(IEnumerable<QuotationItemEntity>? items) =>
		items?.OrderBy(item => item.RowId).Select(item => item.Description).FirstOrDefault();
}
