using System.Security.Cryptography;
using System.Text;

namespace InvoiceService.Domain.ValueObjects;

/// <summary>
/// Single shared source for every receipt-creation path's idempotency Guid
/// (docs/specs/sepidardb-provider-development-roadmap.md, Item B - "a
/// shared, reusable component ... used by both paths instead of two
/// separate copies"). Each path keeps its own business rule (an invoice
/// receipt is scoped to its invoice, a quotation receipt to its quotation,
/// a standalone receipt to a customer + client-supplied key) - what this
/// unifies is the mechanics of turning that identity into one deterministic
/// string, not the business rules themselves. Invoice/quotation receipts
/// deliberately use a stable, unhashed value (their own document reference
/// makes it human-traceable and CT processing must be able to resolve the
/// source document from it); a standalone receipt has no single natural
/// integer key, so it hashes its (customer, client key) pair instead.
/// </summary>
public static class ReceiptIdempotencyKey
{
	public static string ForInvoice(int invoiceProviderId) => $"corevia-invoice-receipt-{invoiceProviderId}";

	public static string ForQuotation(int quotationProviderId) => $"corevia-quotation-receipt-{quotationProviderId}";

	public static string ForStandalone(int customerProviderId, string idempotencyKey) =>
		Hash($"corevia-standalone-receipt-{customerProviderId}-{idempotencyKey}");

	private static string Hash(string value)
	{
		var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
		return $"corevia-{Convert.ToHexString(hash)[..28].ToLowerInvariant()}";
	}
}
