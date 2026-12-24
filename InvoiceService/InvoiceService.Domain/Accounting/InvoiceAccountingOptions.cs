namespace InvoiceService.Domain.Accounting;

/// <summary>
/// Customer-scoped document/accounting stages. Payment-routing keys remain
/// separate and are read from the invoice description by InvoiceApprovalOptions.
/// </summary>
public sealed class InvoiceAccountingOptions
{
	public const string SectionName = "InvoiceAccounting";

	/// <summary>
	/// Optional per-stage ownership policy. Existing Stages configuration remains
	/// supported and maps enabled stages to CoreviaManaged.
	/// </summary>
	public Dictionary<string, string> StageModes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// Allows a customer to receive and account for a payment before the
	/// externally-created invoice voucher exists. The default preserves the
	/// original prerequisite for customers such as Nikplus.
	/// </summary>
	public bool AllowReceiptBeforeInvoiceVoucher { get; set; }

    public string[] Stages { get; set; } =
    [
        InvoiceAccountingStages.InvoiceVoucher,
        InvoiceAccountingStages.ReceiptVoucher,
        InvoiceAccountingStages.PaymentNotice,
        InvoiceAccountingStages.DetailedAccountDeduction
    ];

	public bool HasStage(string stage)
		=> GetStageMode(stage) != InvoiceAccountingStageModes.Disabled;

	public string GetStageMode(string stage)
	{
		if (StageModes is not null && StageModes.TryGetValue(stage, out var configuredMode))
		{
			return InvoiceAccountingStageModes.Normalize(configuredMode);
		}

		return (Stages ?? Array.Empty<string>())
			.Any(value => string.Equals(value?.Trim(), stage, StringComparison.OrdinalIgnoreCase))
			? InvoiceAccountingStageModes.CoreviaManaged
			: InvoiceAccountingStageModes.Disabled;
	}

	public bool IsCoreviaManaged(string stage)
		=> string.Equals(GetStageMode(stage), InvoiceAccountingStageModes.CoreviaManaged, StringComparison.Ordinal);

	public bool IsExternallyManaged(string stage)
		=> GetStageMode(stage) is InvoiceAccountingStageModes.ExternalManaged
			or InvoiceAccountingStageModes.ExternalRequiredWait;
}

public static class InvoiceAccountingStages
{
    public const string PaymentNotice = "PaymentNotice";
    public const string InvoiceVoucher = "InvoiceVoucher";
    public const string ReceiptVoucher = "ReceiptVoucher";
    public const string DetailedAccountDeduction = "DetailedAccountDeduction";
}

public static class InvoiceAccountingStageModes
{
	public const string Disabled = "Disabled";
	public const string CoreviaManaged = "CoreviaManaged";
	public const string ExternalManaged = "ExternalManaged";
	public const string ExternalRequiredWait = "ExternalRequiredWait";

	public static string Normalize(string? value)
	{
		if (string.Equals(value?.Trim(), CoreviaManaged, StringComparison.OrdinalIgnoreCase))
			return CoreviaManaged;
		if (string.Equals(value?.Trim(), ExternalManaged, StringComparison.OrdinalIgnoreCase))
			return ExternalManaged;
		if (string.Equals(value?.Trim(), ExternalRequiredWait, StringComparison.OrdinalIgnoreCase))
			return ExternalRequiredWait;
		return Disabled;
	}
}
