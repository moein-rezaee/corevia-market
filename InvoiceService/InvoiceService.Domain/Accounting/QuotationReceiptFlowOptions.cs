namespace InvoiceService.Domain.Accounting;

/// <summary>
/// Customer-scoped policy for the Woo quotation-origin receipt flow. It is deliberately
/// separate from InvoiceAccountingOptions so existing invoice/POS customers retain
/// their current defaults. Bind from the customer's Consul-first configuration.
/// </summary>
public sealed class QuotationReceiptFlowOptions
{
    public const string SectionName = "QuotationReceiptFlow";

    public bool Enabled { get; set; }

    /// <summary>
    /// The structured marker key read from the quotation's Description to select
    /// which configured gateway's account mapping applies, e.g. "GATEWAY:zarinpal"
    /// with the default key below. Free-text parsing of the description is not
    /// used; only this KEY:value marker is recognized (same convention as
    /// InvoiceApprovalOptions.PosDeviceKey/PosTypeKey).
    /// </summary>
    public string GatewayMarkerKey { get; set; } = "GATEWAY";

    /// <summary>
    /// When true, a paid quotation whose gateway token has no entry in <see cref="Gateways"/> is skipped
    /// with an information log instead of failing the event (which is retried indefinitely). A gateway
    /// that is configured but has invalid account references still fails. Default false keeps the
    /// fail-closed behavior for other customers; ItPaj enables it so only its mapped gateway gets a receipt.
    /// </summary>
    public bool SkipUnmappedGateways { get; set; }

    public bool IsGatewayConfigured(string? token)
        => !string.IsNullOrWhiteSpace(token) && Gateways.ContainsKey(token.Trim());

    /// <summary>
    /// RPA.ReceiptHeader.State to write. Sepidar-wide convention (2 = approved),
    /// same default as InvoiceApproval:ReceiptApprovedStateRef; override only if
    /// this customer's Sepidar setup uses a different approved-state value.
    /// </summary>
    public int ReceiptStateRef { get; set; } = 2;

    /// <summary>
    /// Customer-wide default for <see cref="GatewayReceiptAccountMapping.PaymentRegistrationMode"/>
    /// when a gateway entry leaves it unset. "ReceiptPos" (default) matches Sepidar setups that
    /// represent an internet payment gateway the same way as a physical POS/card terminal
    /// (RPA.Pos + RPA.ReceiptPos, selected by <see cref="GatewayReceiptAccountMapping.PosRef"/>);
    /// "ReceiptDraft" is for customers that model it as a plain bank deposit (RPA.ReceiptDraft,
    /// selected by <see cref="GatewayReceiptAccountMapping.BankAccountRef"/>). This is a customer
    /// Consul config value, not a secret - no Vault involvement.
    /// </summary>
    public string DefaultPaymentRegistrationMode { get; set; } = QuotationReceiptPaymentRegistrationModes.ReceiptPos;

    public Dictionary<string, string> StageModes { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, GatewayReceiptAccountMapping> Gateways { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public string GetStageMode(string stage)
        => StageModes.TryGetValue(stage, out var mode)
            ? InvoiceAccountingStageModes.Normalize(mode)
            : InvoiceAccountingStageModes.Disabled;

    public bool TryGetGateway(string? token, out GatewayReceiptAccountMapping? mapping)
    {
        mapping = null;
        if (!Enabled || string.IsNullOrWhiteSpace(token) ||
            !Gateways.TryGetValue(token.Trim(), out var configured) ||
            !configured.HasValidAccountReferences(DefaultPaymentRegistrationMode))
        {
            return false;
        }

        mapping = configured;
        return true;
    }
}

/// <summary>
/// How Sepidar represents where a quotation-origin receipt's money is held. Config-driven
/// (per-gateway, falling back to <see cref="QuotationReceiptFlowOptions.DefaultPaymentRegistrationMode"/>)
/// so the write path is never hardcoded to one representation.
/// </summary>
public static class QuotationReceiptPaymentRegistrationModes
{
    public const string ReceiptPos = "ReceiptPos";
    public const string ReceiptDraft = "ReceiptDraft";

    public static string Normalize(string? mode)
        => string.Equals(mode, ReceiptDraft, StringComparison.OrdinalIgnoreCase)
            ? ReceiptDraft
            : ReceiptPos;
}

public static class QuotationReceiptStages
{
    public const string Receipt = "Receipt";
    public const string ReceiptVoucher = "ReceiptVoucher";
    public const string DetailedAccountDeduction = "DetailedAccountDeduction";
}

/// <summary>
/// All accounting references for one payment gateway must be explicit. The new
/// flow must not infer them from an invoice, historic voucher, or a numeric fallback.
/// </summary>
public sealed class GatewayReceiptAccountMapping
{
    /// <summary>
    /// Overrides <see cref="QuotationReceiptFlowOptions.DefaultPaymentRegistrationMode"/> for this
    /// gateway only. Null/empty uses the customer-wide default.
    /// </summary>
    public string? PaymentRegistrationMode { get; set; }

    /// <summary>RPA.Pos.PosId. Required when the resolved mode is ReceiptPos.</summary>
    public int? PosRef { get; set; }

    /// <summary>RPA.BankAccount.BankAccountId. Required when the resolved mode is ReceiptDraft.</summary>
    public int? BankAccountRef { get; set; }

    public int DebitAccountSLRef { get; set; }
    public int DebitDLRef { get; set; }
    public int CreditAccountSLRef { get; set; }
    public int CreditDLRef { get; set; }

    /// <summary>When true, a captured Woo payment without its gateway transaction ID is rejected and retried for correction instead of creating an untraceable POS receipt.</summary>
    public bool RequireTransactionId { get; set; }

    public string ResolveRegistrationMode(string? customerDefault)
        => QuotationReceiptPaymentRegistrationModes.Normalize(
            string.IsNullOrWhiteSpace(PaymentRegistrationMode) ? customerDefault : PaymentRegistrationMode);

    public bool HasValidAccountReferences(string? customerDefault)
    {
        if (DebitAccountSLRef <= 0 || DebitDLRef <= 0 || CreditAccountSLRef <= 0 || CreditDLRef <= 0)
        {
            return false;
        }

        return ResolveRegistrationMode(customerDefault) == QuotationReceiptPaymentRegistrationModes.ReceiptPos
            ? PosRef is > 0
            : BankAccountRef is > 0;
    }
}
