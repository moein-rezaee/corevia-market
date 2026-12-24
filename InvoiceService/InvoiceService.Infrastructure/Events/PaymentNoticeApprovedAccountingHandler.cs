using EventBus.Abstractions;
using ErrorHandling.Core.Exceptions;
using InvoiceService.Contracts.Events;
using InvoiceService.Domain.Ports;
using Microsoft.Extensions.Logging;

namespace InvoiceService.Infrastructure.Events;

internal sealed class PaymentNoticeApprovedAccountingHandler(
	IPaymentNoticeAccountingRepository accountingRepository,
	ILogger<PaymentNoticeApprovedAccountingHandler> logger) : IEventHandler<PaymentNoticeApprovedIntegrationEvent>
{
	private readonly IPaymentNoticeAccountingRepository _accountingRepository = accountingRepository;
	private readonly ILogger<PaymentNoticeApprovedAccountingHandler> _logger = logger;

	public async Task HandleAsync(PaymentNoticeApprovedIntegrationEvent @event, CancellationToken cancellationToken = default)
	{
		PaymentNoticeAccountingApplyResult result;
		try
		{
			result = await _accountingRepository
				.ApplyApprovedPaymentNoticeAsync(
					new PaymentNoticeAccountingApplyRequest(
						@event.ReceiptId,
						@event.InvoiceId,
						@event.EventId.ToString("D"),
						@event.ReceiptAmount,
						@event.TotalAmount,
						@event.Date),
					cancellationToken)
				.ConfigureAwait(false);
		}
		catch (BadRequestException ex) when (string.Equals(ex.ErrorCode, "PaymentNoticeInvoiceNotResolved", StringComparison.Ordinal))
		{
			// Legacy outbox rows created before the CT ownership filter may not
			// represent a Corevia receipt. This is terminal, not transient; ack it
			// so one invalid row cannot produce an unbounded retry log.
			_logger.LogWarning(
				"Ignoring legacy payment-notice event with no Corevia invoice link. ReceiptId={ReceiptId}, InvoiceId={InvoiceId}, EventId={EventId}",
				@event.ReceiptId,
				@event.InvoiceId,
				@event.EventId);
			return;
		}

		if (result.Skipped)
		{
			_logger.LogInformation(
				"Approved payment notice accounting was skipped by customer policy. ReceiptId={ReceiptId}, InvoiceId={InvoiceId}, StageMode={StageMode}, EventId={EventId}",
				@event.ReceiptId,
				@event.InvoiceId,
				result.SkipReason,
				@event.EventId);
			return;
		}

		if (!result.Applied)
		{
			_logger.LogInformation(
				"Approved payment notice accounting was already applied. ReceiptId={ReceiptId}, InvoiceId={InvoiceId}, CustomerId={CustomerId}, EventId={EventId}",
				@event.ReceiptId,
				result.InvoiceId,
				result.CustomerId,
				@event.EventId);
			return;
		}

		_logger.LogInformation(
			"Applied approved payment notice accounting. ReceiptId={ReceiptId}, InvoiceId={InvoiceId}, CustomerId={CustomerId}, CustomerPartyRef={CustomerPartyRef}, DLRef={DLRef}, Amount={Amount}, EventId={EventId}",
			@event.ReceiptId,
			result.InvoiceId,
			result.CustomerId,
			result.CustomerPartyRef,
			result.CustomerDlRef,
			result.Amount,
			@event.EventId);
	}
}
