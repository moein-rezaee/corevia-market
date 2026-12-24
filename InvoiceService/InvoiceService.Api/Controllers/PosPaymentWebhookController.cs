using System.Globalization;
using ErrorHandling.Core.Exceptions;
using InvoiceService.Api.Contracts.Common;
using InvoiceService.Api.Contracts.PosPayments;
using InvoiceService.Domain.Clients;
using InvoiceService.Domain.Ports;
using InvoiceService.Infrastructure.Events;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace InvoiceService.Api.Controllers;

[ApiController]
[Route("v1/api/[controller]")]
public sealed class PosPaymentWebhookController(
	IApprovedInvoiceReceiptService approvedInvoiceReceiptService,
	IPendingPosPaymentStore pendingPosPaymentStore,
	IOptions<PosPaymentCallbackOptions> callbackOptions,
	IHostEnvironment hostEnvironment,
	ILogger<PosPaymentWebhookController> logger) : ControllerBase
{
	private readonly IApprovedInvoiceReceiptService _approvedInvoiceReceiptService = approvedInvoiceReceiptService;
	private readonly IPendingPosPaymentStore _pendingPosPaymentStore = pendingPosPaymentStore;
	private readonly PosPaymentCallbackOptions _callbackOptions = callbackOptions.Value;
	private readonly bool _isProduction = hostEnvironment.IsProduction();
	private readonly ILogger<PosPaymentWebhookController> _logger = logger;

	[HttpPost("Confirm")]
	[Authorize(Policy = "PosPaymentConfirmation")]
	[ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
	[ProducesResponseType(StatusCodes.Status202Accepted)]
	public async Task<IActionResult> Confirm(
	    [FromBody] ConfirmPosInvoicePaymentRequest request,
	    CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(request.RequestId) ||
		    string.IsNullOrWhiteSpace(request.InvoiceId))
		{
			return BadRequest(new { error = "RequestId and InvoiceId are required." });
		}

		var pending = await _pendingPosPaymentStore
		    .GetByRequestIdAsync(request.RequestId, cancellationToken)
		    .ConfigureAwait(false);

		if (pending?.Completed == true)
		{
			_logger.LogInformation(
			    "Duplicate POS confirmation ignored because payment request is already completed. InvoiceId={InvoiceId}, RequestId={RequestId}",
			    request.InvoiceId,
			    request.RequestId);
			return Accepted();
		}

		if (!request.IsSuccessful && _isProduction)
		{
			_logger.LogInformation(
			    "POS webhook reported unsuccessful payment. InvoiceId={InvoiceId}, InvoiceNumber={InvoiceNumber}, ResponseCode={ResponseCode}",
			    request.InvoiceId,
			    request.InvoiceNumber,
			    request.ResponseCode);
			if (pending is not null)
			{
				await MarkCompletedAsync(pending, cancellationToken).ConfigureAwait(false);
			}
			return Accepted();
		}
		if (!_isProduction)
		{
			_logger.LogWarning("Non-production POS confirmation is test-approved. InvoiceId={InvoiceId}, RequestId={RequestId}, ResponseCode={ResponseCode}", request.InvoiceId, request.RequestId, request.ResponseCode);
		}

		if (string.IsNullOrWhiteSpace(request.TransactionReference) && _isProduction)
		{
			return BadRequest(new { error = "TransactionReference is required." });
		}

		var receiptId = await _approvedInvoiceReceiptService
		    .CreateApprovedReceiptAsync(
		        request.InvoiceId,
		        request.RequestId,
		    request.TransactionReference ?? $"test-pos-{request.RequestId}",
		        request.InvoiceNumber,
		    request.PaidAt,
		    request.Amount,
		    cancellationToken,
		    allowTestApproval: !_isProduction)
		    .ConfigureAwait(false);

		if (pending is not null)
		{
			await MarkCompletedAsync(pending, cancellationToken).ConfigureAwait(false);
		}

		return StatusCode(StatusCodes.Status201Created, new IdResponse(receiptId));
	}

	[HttpPost("Callback/{callbackToken}")]
	[AllowAnonymous]
	[ProducesResponseType(typeof(IdResponse), StatusCodes.Status201Created)]
	[ProducesResponseType(StatusCodes.Status202Accepted)]
	public async Task<IActionResult> Callback(
	    string callbackToken,
	    [FromBody] PosPurchaseCallbackResult request,
	    CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(callbackToken))
		{
			throw new BadRequestException("Callback token is required.", "PosCallbackTokenRequired");
		}

		var pending = await _pendingPosPaymentStore
		    .GetByCallbackTokenAsync(callbackToken, cancellationToken)
		    .ConfigureAwait(false);

		if (pending is null)
		{
			throw new NotFoundException("POS payment callback token was not found or has expired.", "PosCallbackTokenNotFound");
		}

		if (pending.Completed)
		{
			_logger.LogInformation(
			    "Duplicate POS callback ignored because payment request is already completed. InvoiceId={InvoiceId}, RequestId={RequestId}",
			    pending.InvoiceId,
			    pending.RequestId);
			return Accepted();
		}

		if (!request.IsSuccessful && _isProduction)
		{
			_logger.LogInformation(
			    "POS callback reported unsuccessful payment. InvoiceId={InvoiceId}, RequestId={RequestId}, ResponseCode={ResponseCode}",
			    pending.InvoiceId,
			    pending.RequestId,
			    request.ResponseCode);
			await MarkCompletedAsync(pending, cancellationToken).ConfigureAwait(false);
			return Accepted();
		}
		if (!_isProduction)
		{
			_logger.LogWarning("Non-production POS callback is test-approved. InvoiceId={InvoiceId}, RequestId={RequestId}, ResponseCode={ResponseCode}", pending.InvoiceId, pending.RequestId, request.ResponseCode);
		}

		var paidAmount = _isProduction ? ParseApprovedAmount(request.ApprovedAmount) : pending.Amount;
		if (_isProduction && paidAmount != pending.Amount)
		{
			throw new BadRequestException("POS approved amount does not match the pending invoice payment amount.", "PosPaidAmountMismatch");
		}

		var transactionReference = FirstNonEmpty(
		    request.RetrievalReferenceNumber,
		    request.TraceNumber);
		if (string.IsNullOrWhiteSpace(transactionReference) && _isProduction)
		{
			throw new BadRequestException("POS transaction reference is required.", "PosTransactionReferenceRequired");
		}

		transactionReference ??= $"test-pos-{pending.RequestId}";

		var receiptId = await _approvedInvoiceReceiptService
		    .CreateApprovedReceiptAsync(
		        pending.InvoiceId,
		        pending.RequestId,
		        transactionReference,
		        pending.InvoiceNumber,
		    DateTime.Now,
		    paidAmount,
		    cancellationToken,
		    allowTestApproval: !_isProduction)
		    .ConfigureAwait(false);

		await MarkCompletedAsync(pending, cancellationToken).ConfigureAwait(false);
		return StatusCode(StatusCodes.Status201Created, new IdResponse(receiptId));
	}

	private Task MarkCompletedAsync(
	    PendingPosInvoicePayment pending,
	    CancellationToken cancellationToken)
	{
		var ttl = TimeSpan.FromMinutes(_callbackOptions.CompletedTtlMinutes <= 0 ? 1440 : _callbackOptions.CompletedTtlMinutes);
		return _pendingPosPaymentStore.MarkCompletedAsync(pending, ttl, cancellationToken);
	}

	private static decimal ParseApprovedAmount(string? approvedAmount)
	{
		if (string.IsNullOrWhiteSpace(approvedAmount) ||
		    !decimal.TryParse(approvedAmount, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount) ||
		    amount <= 0)
		{
			throw new BadRequestException("A positive POS approved amount is required.", "PosApprovedAmountRequired");
		}

		return amount;
	}

	private static string? FirstNonEmpty(params string?[] values)
	{
		foreach (var value in values)
		{
			if (!string.IsNullOrWhiteSpace(value))
			{
				return value;
			}
		}

		return null;
	}
}
