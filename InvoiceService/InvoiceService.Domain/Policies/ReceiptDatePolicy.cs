namespace InvoiceService.Domain.Policies;

/// <summary>
/// Sepidar receipt business dates are calendar dates. CreationDate remains the
/// timestamp of the write and must not be normalized by this policy.
/// </summary>
public static class ReceiptDatePolicy
{
    public static DateTime Normalize(DateTime value)
        => (value == default ? DateTime.Now : value).Date;
}
