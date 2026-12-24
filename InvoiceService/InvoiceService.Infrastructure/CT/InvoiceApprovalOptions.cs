namespace InvoiceService.Infrastructure.CT;

internal sealed class InvoiceApprovalOptions
{
    public const string SectionName = "InvoiceApproval";
    public int[] ApprovedStateRefs { get; set; } = [2];
    public bool CreateReceiptOnApproval { get; set; } = true;
    public string PosAndPaymentGatewayKey { get; set; } = "POS_AND_PAYMENT_GATEWAY";
    public string PosOnlyKey { get; set; } = "POS_ONLY";
    public string ReceiptOnlyKey { get; set; } = "RECEIPT_ONLY";
    public string DefaultPosDeviceCode { get; set; } = "sep-main";
    public string PosDeviceKey { get; set; } = "POS_DEVICE";
    public string PosTypeKey { get; set; } = "POS_TYPE";
    public List<InvoicePosDeviceOptions> PosDevices { get; set; } = [];
    public int DefaultPaymentGatewayRef { get; set; } = 1;
    public bool CreateApprovedReceiptOnApproval { get; set; } = true;
    public bool SettleInvoiceRemainderAfterReceipt { get; set; }
    public int ReceiptBankAccountRef { get; set; }
    public int ReceiptPosRef { get; set; }
    public int ReceiptApprovedStateRef { get; set; } = 2;
    public int ReceiptDefaultStateRef { get; set; } = 1;
    public string ReceiptDescriptionTemplate { get; set; } = "بابت فاکتور به شماره {Number}";
}

internal sealed class InvoicePosDeviceOptions
{
    public string Code { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
}
