using EventBus.Abstractions;
using InvoiceService.Domain.Accounting;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WooIntegrationEvents;

namespace InvoiceService.Infrastructure.Events;

/// <summary>
/// Consumes the durable WooQuotationCreated event published by OrderService
/// after a Woo-origin SLS.Quotation transaction commits, and creates the
/// matching Sepidar receipt with no fabricated invoice reference. See
/// docs/specs/woo-quotation-receipt-flow.md.
/// The RabbitMQ consumer's inbox (EventBus:InboxEnabled) provides
/// delivery-level idempotency; CreateBasedOnQuotationAsync's deterministic
/// corevia-quotation-receipt-<id> Guid provides write-level idempotency, so
/// duplicate/concurrent delivery of the same event always resolves to the
/// same receipt.
/// </summary>
internal sealed class WooQuotationReceiptHandler(
	IReceiptRepository receiptRepository,
	IOptions<QuotationReceiptFlowOptions> options,
	ILogger<WooQuotationReceiptHandler> logger) : IEventHandler<WooQuotationCreated>
{
	private readonly IReceiptRepository _receiptRepository = receiptRepository;
	private readonly QuotationReceiptFlowOptions _options = options.Value;
	private readonly ILogger<WooQuotationReceiptHandler> _logger = logger;

	public async Task HandleAsync(WooQuotationCreated @event, CancellationToken cancellationToken = default)
	{
		if (!_options.Enabled)
		{
			_logger.LogDebug(
				"Woo quotation receipt flow is disabled; ignoring event for quotation {QuotationId}.",
				@event.QuotationBusinessId);
			return;
		}

		var paymentCaptured = ReadMarker(@event.Description, "PAYMENT_CAPTURED");
		if (string.Equals(paymentCaptured, "0", StringComparison.Ordinal))
		{
			_logger.LogInformation(
				"Woo quotation receipt skipped because the persisted payment marker says unpaid. QuotationId={QuotationId}",
				@event.QuotationBusinessId);
			return;
		}
		if (!string.Equals(paymentCaptured, "1", StringComparison.Ordinal))
		{
			throw new InvalidOperationException(
				$"Woo quotation '{@event.QuotationBusinessId}' has no valid PAYMENT_CAPTURED marker; refusing to infer payment state.");
		}

		var gatewayToken = ReadMarker(@event.Description, _options.GatewayMarkerKey);
		if (gatewayToken is null)
		{
			throw new InvalidOperationException(
				$"Paid Woo quotation '{@event.QuotationBusinessId}' has no structured '{_options.GatewayMarkerKey}:<token>' marker.");
		}

		if (_options.SkipUnmappedGateways && !_options.IsGatewayConfigured(gatewayToken))
		{
			_logger.LogInformation(
				"Woo quotation receipt skipped because gateway '{Gateway}' has no QuotationReceiptFlow mapping. QuotationId={QuotationId}",
				gatewayToken,
				@event.QuotationBusinessId);
			return;
		}

		if (!_options.TryGetGateway(gatewayToken, out var gateway) || gateway is null)
		{
			throw new InvalidOperationException(
				$"Paid Woo quotation '{@event.QuotationBusinessId}' has no valid QuotationReceiptFlow account mapping for gateway '{gatewayToken}'.");
		}

		var transactionId = ReadMarker(@event.Description, "TRANSACTION_ID");
		if (gateway.RequireTransactionId && string.IsNullOrWhiteSpace(transactionId))
		{
			throw new InvalidOperationException(
				$"Paid Woo quotation '{@event.QuotationBusinessId}' has no TRANSACTION_ID marker, but gateway '{gatewayToken}' requires one.");
		}

		var receipt = await _receiptRepository
			.CreateBasedOnQuotationAsync(
				new QuotationReceipt
				{
					QuotationId = @event.QuotationBusinessId,
					GatewayToken = gatewayToken,
					TransactionId = transactionId
				},
				cancellationToken)
			.ConfigureAwait(false);

		_logger.LogInformation(
			"Woo quotation receipt {ReceiptId} ensured for quotation {QuotationId}. EventId={EventId}",
			receipt.Id,
			@event.QuotationBusinessId,
			@event.EventId);
	}

	// Same KEY:value / KEY=value structured-marker convention as
	// InvoiceApprovedReceiptHandler's POS_DEVICE/POS_TYPE selectors - never
	// loose free-text parsing of the description.
	private static string? ReadMarker(string? description, string key)
	{
		if (string.IsNullOrWhiteSpace(description) || string.IsNullOrWhiteSpace(key))
		{
			return null;
		}

		foreach (var separator in new[] { ":", "=" })
		{
			var marker = key.Trim() + separator;
			var start = description.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
			if (start < 0)
			{
				continue;
			}

			start += marker.Length;
			var end = start;
			while (end < description.Length && !char.IsWhiteSpace(description[end]) && !";,|)".Contains(description[end]))
			{
				end++;
			}

			var value = description[start..end].Trim();
			return value.Length == 0 ? null : Uri.UnescapeDataString(value);
		}

		return null;
	}
}
