using InvoiceService.Domain.ValueObjects;
using Xunit;

namespace InvoiceService.Infrastructure.Tests;

/// <summary>
/// Item B (docs/specs/sepidardb-provider-development-roadmap.md): the single
/// shared component all three receipt-creation paths now use for their
/// idempotency Guid, replacing three separate copies.
/// </summary>
public sealed class ReceiptIdempotencyKeyTests
{
	[Fact]
	public void ForInvoice_IsStableAndScopedToInvoice()
	{
		Assert.Equal("corevia-invoice-receipt-42", ReceiptIdempotencyKey.ForInvoice(42));
		Assert.Equal(ReceiptIdempotencyKey.ForInvoice(42), ReceiptIdempotencyKey.ForInvoice(42));
		Assert.NotEqual(ReceiptIdempotencyKey.ForInvoice(42), ReceiptIdempotencyKey.ForInvoice(43));
	}

	[Fact]
	public void ForQuotation_IsStableAndScopedToQuotation()
	{
		Assert.Equal("corevia-quotation-receipt-7", ReceiptIdempotencyKey.ForQuotation(7));
		Assert.Equal(ReceiptIdempotencyKey.ForQuotation(7), ReceiptIdempotencyKey.ForQuotation(7));
		Assert.NotEqual(ReceiptIdempotencyKey.ForQuotation(7), ReceiptIdempotencyKey.ForQuotation(8));
	}

	[Fact]
	public void ForStandalone_IsDeterministic_AndScopedToBothCustomerAndClientKey()
	{
		var a = ReceiptIdempotencyKey.ForStandalone(1, "order-abc");
		var again = ReceiptIdempotencyKey.ForStandalone(1, "order-abc");
		var differentCustomer = ReceiptIdempotencyKey.ForStandalone(2, "order-abc");
		var differentKey = ReceiptIdempotencyKey.ForStandalone(1, "order-xyz");

		Assert.Equal(a, again);
		Assert.NotEqual(a, differentCustomer);
		Assert.NotEqual(a, differentKey);
		Assert.StartsWith("corevia-", a);
	}

	[Fact]
	public void AllThreeKinds_NeverCollideWithEachOther()
	{
		var invoice = ReceiptIdempotencyKey.ForInvoice(1);
		var quotation = ReceiptIdempotencyKey.ForQuotation(1);
		var standalone = ReceiptIdempotencyKey.ForStandalone(1, "1");

		Assert.NotEqual(invoice, quotation);
		Assert.NotEqual(invoice, standalone);
		Assert.NotEqual(quotation, standalone);
	}
}
