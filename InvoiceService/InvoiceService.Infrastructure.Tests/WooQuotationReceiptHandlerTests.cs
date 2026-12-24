using InvoiceService.Domain.Accounting;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using InvoiceService.Infrastructure.Events;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WooIntegrationEvents;
using Xunit;

namespace InvoiceService.Infrastructure.Tests;

public sealed class WooQuotationReceiptHandlerTests
{
	private static QuotationReceiptFlowOptions EnabledOptions(string token = "zarinpal") => new()
	{
		Enabled = true,
		GatewayMarkerKey = "GATEWAY",
		Gateways = new Dictionary<string, GatewayReceiptAccountMapping>(StringComparer.OrdinalIgnoreCase)
		{
			[token] = new GatewayReceiptAccountMapping
			{
				PosRef = 10,
				DebitAccountSLRef = 20,
				DebitDLRef = 21,
				CreditAccountSLRef = 30,
				CreditDLRef = 31,
				RequireTransactionId = true
			}
		}
	};

	private static WooQuotationCreated BuildEvent(string? description) => new()
	{
		QuotationBusinessId = "sepidar-quotation-123",
		Description = description
	};

	[Fact]
	public async Task HandleAsync_CreatesReceipt_WhenGatewayMarkerIsPresentAndConfigured()
	{
		var repository = new FakeReceiptRepository();
		var handler = new WooQuotationReceiptHandler(
			repository,
			Options.Create(EnabledOptions()),
			NullLogger<WooQuotationReceiptHandler>.Instance);

		await handler.HandleAsync(BuildEvent("PAYMENT_CAPTURED:1 | سفارش ووکامرس 55 * GATEWAY:zarinpal * TRANSACTION_ID:abc"));

		Assert.Equal(1, repository.CreateCallCount);
		Assert.Equal("sepidar-quotation-123", repository.LastRequest?.QuotationId);
		Assert.Equal("zarinpal", repository.LastRequest?.GatewayToken);
		Assert.Equal("abc", repository.LastRequest?.TransactionId);
	}

	[Fact]
	public async Task HandleAsync_DecodesEscapedGatewayAndTransactionMarkers()
	{
		var repository = new FakeReceiptRepository();
		var handler = new WooQuotationReceiptHandler(
			repository,
			Options.Create(EnabledOptions(token: "WC_Sep_Payment_Gateway")),
			NullLogger<WooQuotationReceiptHandler>.Instance);

		await handler.HandleAsync(BuildEvent(
			"PAYMENT_CAPTURED:1 | GATEWAY:WC_Sep_Payment_Gateway | TRANSACTION_ID:TX%2012%7C34"));

		Assert.Equal(1, repository.CreateCallCount);
		Assert.Equal("WC_Sep_Payment_Gateway", repository.LastRequest?.GatewayToken);
		Assert.Equal("TX 12|34", repository.LastRequest?.TransactionId);
	}

	[Theory]
	[InlineData("PAYMENT_CAPTURED:0 | GATEWAY:zarinpal")]
	public async Task HandleAsync_DoesNotCreateReceipt_WhenPaymentWasNotCaptured(string description)
	{
		var repository = new FakeReceiptRepository();
		var handler = new WooQuotationReceiptHandler(
			repository,
			Options.Create(EnabledOptions()),
			NullLogger<WooQuotationReceiptHandler>.Instance);

		await handler.HandleAsync(BuildEvent(description));

		Assert.Equal(0, repository.CreateCallCount);
	}

	[Theory]
	[InlineData("GATEWAY:zarinpal")]
	[InlineData("PAYMENT_CAPTURED:true | GATEWAY:zarinpal")]
	public async Task HandleAsync_ThrowsAndDoesNotCreateReceipt_WhenPaymentMarkerIsMissingOrInvalid(string description)
	{
		var repository = new FakeReceiptRepository();
		var handler = new WooQuotationReceiptHandler(
			repository,
			Options.Create(EnabledOptions()),
			NullLogger<WooQuotationReceiptHandler>.Instance);

		await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(BuildEvent(description)));

		Assert.Equal(0, repository.CreateCallCount);
	}

	[Fact]
	public async Task HandleAsync_SkipsSilently_WhenFlowDisabled()
	{
		var repository = new FakeReceiptRepository();
		var options = EnabledOptions();
		options.Enabled = false;
		var handler = new WooQuotationReceiptHandler(
			repository,
			Options.Create(options),
			NullLogger<WooQuotationReceiptHandler>.Instance);

		await handler.HandleAsync(BuildEvent("GATEWAY:zarinpal"));

		Assert.Equal(0, repository.CreateCallCount);
	}

	[Fact]
	public async Task HandleAsync_SkipsSilently_WhenNoGatewayMarkerFound()
	{
		var repository = new FakeReceiptRepository();
		var handler = new WooQuotationReceiptHandler(
			repository,
			Options.Create(EnabledOptions()),
			NullLogger<WooQuotationReceiptHandler>.Instance);

		await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(BuildEvent("PAYMENT_CAPTURED:1 | سفارش ووکامرس 55 بدون نشانگر درگاه")));

		Assert.Equal(0, repository.CreateCallCount);
	}

	[Fact]
	public async Task HandleAsync_SkipsSilently_WhenDescriptionIsNull()
	{
		var repository = new FakeReceiptRepository();
		var handler = new WooQuotationReceiptHandler(
			repository,
			Options.Create(EnabledOptions()),
			NullLogger<WooQuotationReceiptHandler>.Instance);

		await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(BuildEvent(description: null)));

		Assert.Equal(0, repository.CreateCallCount);
	}

	[Fact]
	public async Task HandleAsync_SkipsWithoutThrowing_WhenUnmappedGatewaysAreSkippedByConfig()
	{
		var repository = new FakeReceiptRepository();
		var options = EnabledOptions(token: "zarinpal");
		options.SkipUnmappedGateways = true;
		var handler = new WooQuotationReceiptHandler(
			repository,
			Options.Create(options),
			NullLogger<WooQuotationReceiptHandler>.Instance);

		await handler.HandleAsync(BuildEvent("PAYMENT_CAPTURED:1 | GATEWAY:unconfigured-gateway | TRANSACTION_ID:abc"));

		Assert.Equal(0, repository.CreateCallCount);
	}

	[Fact]
	public async Task HandleAsync_SkipsSilently_WhenGatewayTokenHasNoConfiguredMapping()
	{
		var repository = new FakeReceiptRepository();
		var handler = new WooQuotationReceiptHandler(
			repository,
			Options.Create(EnabledOptions(token: "zarinpal")),
			NullLogger<WooQuotationReceiptHandler>.Instance);

		await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(BuildEvent("PAYMENT_CAPTURED:1 | GATEWAY:unconfigured-gateway | TRANSACTION_ID:abc")));

		Assert.Equal(0, repository.CreateCallCount);
	}

	[Fact]
	public async Task HandleAsync_SkipsSilently_WhenConfiguredMappingIsIncomplete()
	{
		var repository = new FakeReceiptRepository();
		var options = new QuotationReceiptFlowOptions
		{
			Enabled = true,
			Gateways = new Dictionary<string, GatewayReceiptAccountMapping>(StringComparer.OrdinalIgnoreCase)
			{
				["zarinpal"] = new GatewayReceiptAccountMapping { BankAccountRef = 10 } // missing SL/DL refs
			}
		};
		var handler = new WooQuotationReceiptHandler(
			repository,
			Options.Create(options),
			NullLogger<WooQuotationReceiptHandler>.Instance);

		await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(BuildEvent("PAYMENT_CAPTURED:1 | GATEWAY:zarinpal | TRANSACTION_ID:abc")));

		Assert.Equal(0, repository.CreateCallCount);
	}

	[Fact]
	public async Task HandleAsync_RetriesByThrowing_WhenRequiredTransactionIdIsMissing()
	{
		var repository = new FakeReceiptRepository();
		var handler = new WooQuotationReceiptHandler(
			repository,
			Options.Create(EnabledOptions()),
			NullLogger<WooQuotationReceiptHandler>.Instance);

		await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(BuildEvent("PAYMENT_CAPTURED:1 | GATEWAY:zarinpal")));
		Assert.Equal(0, repository.CreateCallCount);
	}

	[Fact]
	public async Task HandleAsync_SupportsEqualsSeparatorMarkerSyntax()
	{
		var repository = new FakeReceiptRepository();
		var handler = new WooQuotationReceiptHandler(
			repository,
			Options.Create(EnabledOptions()),
			NullLogger<WooQuotationReceiptHandler>.Instance);

		await handler.HandleAsync(BuildEvent("PAYMENT_CAPTURED=1;GATEWAY=zarinpal;TRANSACTION_ID=abc;other=1"));

		Assert.Equal(1, repository.CreateCallCount);
		Assert.Equal("zarinpal", repository.LastRequest?.GatewayToken);
	}

	private sealed class FakeReceiptRepository : IReceiptRepository
	{
		public int CreateCallCount { get; private set; }
		public QuotationReceipt? LastRequest { get; private set; }

		public Task<Receipt> CreateBasedOnInvoiceAsync(Receipt receipt, CancellationToken cancellationToken) =>
			throw new NotSupportedException();

		public Task<Receipt> CreateStandaloneAsync(Receipt receipt, CancellationToken cancellationToken) =>
			throw new NotSupportedException();

		public Task<Receipt> CreateBasedOnQuotationAsync(QuotationReceipt request, CancellationToken cancellationToken)
		{
			CreateCallCount++;
			LastRequest = request;
			return Task.FromResult(new Receipt { Id = "sepidar-receipt-1" });
		}

		public Task<Receipt?> GetByQuotationIdAsync(string quotationId, CancellationToken cancellationToken) =>
			throw new NotSupportedException();
	}
}
