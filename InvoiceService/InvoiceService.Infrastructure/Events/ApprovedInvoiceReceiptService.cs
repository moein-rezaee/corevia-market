using BusinessIdExtension.Core;
using ErrorHandling.Core.Exceptions;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using InvoiceService.Domain.Policies;
using InvoiceService.Infrastructure.CT;
using InvoiceService.Domain.Accounting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace InvoiceService.Infrastructure.Events;

internal sealed class ApprovedInvoiceReceiptService(
	IInvoiceRepository invoiceRepository,
	IReceiptRepository receiptRepository,
	IInvoiceAccountingWorkflow accountingWorkflow,
	IOptions<InvoiceApprovalOptions> options,
    IOptions<InvoiceAccountingOptions> accountingOptions,
    ILogger<ApprovedInvoiceReceiptService> logger) : IApprovedInvoiceReceiptService
{
	private readonly IInvoiceRepository _invoiceRepository = invoiceRepository;
	private readonly IReceiptRepository _receiptRepository = receiptRepository;
	private readonly IInvoiceAccountingWorkflow _accountingWorkflow = accountingWorkflow;
	private readonly InvoiceApprovalOptions _options = options.Value;
	private readonly InvoiceAccountingOptions _accountingOptions = accountingOptions.Value;
	private readonly ILogger<ApprovedInvoiceReceiptService> _logger = logger;

	public async Task<string> CreateInvoiceOnlyReceiptAsync(
	    string invoiceId,
	    int? invoiceNumber,
	    DateTime? paymentDate,
	    CancellationToken cancellationToken = default)
	{
		EnsurePaymentNoticeStageEnabled();
		EnsureReceiptConfiguration();
		var invoice = await GetInvoiceAsync(invoiceId, cancellationToken).ConfigureAwait(false);
		var amount = GetInvoiceAmount(invoice);
		if (!_accountingOptions.AllowReceiptBeforeInvoiceVoucher)
		{
			await _accountingWorkflow.EnsureInvoiceStageAsync(invoiceId, cancellationToken).ConfigureAwait(false);
		}
		var resolvedNumber = invoiceNumber ?? invoice.Number;
		var resolvedDate = ReceiptDatePolicy.Normalize(paymentDate ?? invoice.Date ?? DateTime.Now);
		var receipt = BuildReceipt(
			invoice,
			$"corevia-invoice-only-receipt-{NormalizeKeyPart(invoice.Id)}",
			resolvedNumber,
			resolvedDate,
			amount,
			posRef: null);
		var created = await _receiptRepository.CreateBasedOnInvoiceAsync(receipt, cancellationToken).ConfigureAwait(false);
		_logger.LogInformation("Created receipt-only receipt {ReceiptId} for invoice {InvoiceId}", created.Id, invoiceId);
		return created.Id;
	}

	public async Task<string> CreateApprovedReceiptAsync(
	    string invoiceId,
	    string requestId,
	    string transactionReference,
	    int? invoiceNumber,
	    DateTime? paymentDate,
	    decimal? paidAmount,
	    CancellationToken cancellationToken = default,
	    bool allowTestApproval = false)
	{
		if (string.IsNullOrWhiteSpace(requestId))
		{
			throw new BadRequestException("POS payment request id is required.", "PosPaymentRequestIdRequired");
		}

		if (string.IsNullOrWhiteSpace(transactionReference))
		{
			throw new BadRequestException("POS transaction reference is required.", "PosTransactionReferenceRequired");
		}

		EnsurePaymentNoticeStageEnabled();
		EnsureReceiptConfiguration(posPayment: true);

		var invoice = await GetInvoiceAsync(invoiceId, cancellationToken).ConfigureAwait(false);
		if (!_accountingOptions.AllowReceiptBeforeInvoiceVoucher)
		{
			await _accountingWorkflow.EnsureInvoiceStageAsync(invoiceId, cancellationToken).ConfigureAwait(false);
		}
		var amount = invoice.NetPrice > 0 ? Convert.ToDecimal(invoice.NetPrice.Value) : (paidAmount ?? 0m);
		if (amount <= 0)
			throw new BadRequestException($"Invoice '{invoiceId}' has no payable amount.", "InvoiceAmountRequired");

		if (!allowTestApproval && (paidAmount is null || paidAmount.Value != amount))
		{
			throw new BadRequestException(
			    $"Paid amount does not match invoice '{invoiceId}'.",
			    "PosPaidAmountMismatch");
		}

		var resolvedNumber = invoiceNumber ?? invoice.Number;
		var resolvedDate = ReceiptDatePolicy.Normalize(paymentDate ?? invoice.Date ?? DateTime.Now);
		var receipt = BuildReceipt(
			invoice,
			BuildIdempotencyKey(invoice.Id, requestId, transactionReference),
			resolvedNumber,
			resolvedDate,
			amount,
			_options.ReceiptPosRef);

		var created = await _receiptRepository
		    .CreateBasedOnInvoiceAsync(receipt, cancellationToken)
		    .ConfigureAwait(false);

		_logger.LogInformation(
		    "Created approved receipt {ReceiptId} after POS confirmation for invoice {InvoiceId}",
		    created.Id,
		    invoiceId);

		return created.Id;
	}

	private async Task<Invoice> GetInvoiceAsync(string invoiceId, CancellationToken cancellationToken)
	{
		var invoice = await _invoiceRepository.GetByIdWithItemsAsync(invoiceId, cancellationToken).ConfigureAwait(false);
		if (invoice is null)
			throw new NotFoundException($"Invoice '{invoiceId}' was not found.", "InvoiceNotFound");
		return invoice;
	}

	private decimal GetInvoiceAmount(Invoice invoice)
	{
		var amount = invoice.NetPrice > 0 ? Convert.ToDecimal(invoice.NetPrice.Value) : 0m;
		if (amount <= 0)
			throw new BadRequestException($"Invoice '{invoice.Id}' has no payable amount.", "InvoiceAmountRequired");
		return amount;
	}

	private Receipt BuildReceipt(
		Invoice invoice,
		string idempotencyKey,
		int? invoiceNumber,
		DateTime date,
		decimal amount,
		int? posRef)
	{
		var description = BuildDescription(invoiceNumber);
		return new Receipt
		{
			InvoiceId = invoice.Id,
			IdempotencyKey = idempotencyKey,
			Date = date,
			Description = description,
			Discount = 0,
			PosRef = posRef,
			IssueApprovedOnCreate = _options.CreateApprovedReceiptOnApproval,
			SettleInvoiceRemainder = _options.SettleInvoiceRemainderAfterReceipt,
			ReceiptStateRef = _options.CreateApprovedReceiptOnApproval ? _options.ReceiptApprovedStateRef : _options.ReceiptDefaultStateRef,
			Drafts = posRef.HasValue
				? Array.Empty<ReceiptDraft>()
				: new[] { new ReceiptDraft
				{
					Date = date,
					Description = description,
					Number = BuildDraftNumber(invoiceNumber),
					BankAccountId = BusinessIdGenerator.ToBusinessId(ProviderNames.Sepidar, SepidarEntityNames.BankAccount, _options.ReceiptBankAccountRef),
					Amount = amount
				} }
		};
	}

	private void EnsureReceiptConfiguration(bool posPayment = false)
	{
		if (!_options.CreateReceiptOnApproval)
		{
			throw new InvalidOperationException(
			    "InvoiceApproval:CreateReceiptOnApproval must be enabled for POS-confirmed receipt creation.");
		}

		if (posPayment && _options.ReceiptPosRef <= 0)
		{
			throw new InvalidOperationException(
			    "InvoiceApproval:ReceiptPosRef must be configured before POS receipt creation can run.");
		}

		if (!posPayment && _options.ReceiptBankAccountRef <= 0)
		{
			throw new InvalidOperationException(
			    "InvoiceApproval:ReceiptBankAccountRef must be configured before automatic receipt creation can run.");
		}

		if (_options.CreateApprovedReceiptOnApproval && _options.ReceiptApprovedStateRef <= 0)
		{
			throw new InvalidOperationException(
			    "InvoiceApproval:ReceiptApprovedStateRef must be configured when approved receipt creation is enabled.");
		}

		if (!_options.CreateApprovedReceiptOnApproval && _options.ReceiptDefaultStateRef <= 0)
		{
			throw new InvalidOperationException(
			    "InvoiceApproval:ReceiptDefaultStateRef must be configured when approved receipt creation is disabled.");
		}
	}

	private void EnsurePaymentNoticeStageEnabled()
	{
		var mode = _accountingOptions.GetStageMode(InvoiceAccountingStages.PaymentNotice);
		if (mode == InvoiceAccountingStageModes.Disabled)
		{
			throw new BadRequestException(
				"InvoiceAccounting:PaymentNotice stage is disabled for this customer.",
				"PaymentNoticeStageDisabled");
		}

		if (mode != InvoiceAccountingStageModes.CoreviaManaged)
		{
			throw new BadRequestException(
				$"InvoiceAccounting:PaymentNotice stage is managed externally ({mode}) for this customer.",
				"PaymentNoticeStageExternallyManaged");
		}
	}

	private string BuildDescription(int? invoiceNumber)
	    => _options.ReceiptDescriptionTemplate.Replace(
	        "{Number}",
	        invoiceNumber?.ToString() ?? "unknown",
	        StringComparison.Ordinal);

	private static string BuildDraftNumber(int? invoiceNumber)
	    => invoiceNumber.HasValue
	        ? $"INV-{invoiceNumber.Value}"
	        : $"INV-{Guid.NewGuid():N}"[..20];

	private static string BuildIdempotencyKey(
	    string invoiceId,
	    string requestId,
	    string transactionReference)
	    => $"corevia-pos-receipt-{NormalizeKeyPart(invoiceId)}-{NormalizeKeyPart(requestId)}-{NormalizeKeyPart(transactionReference)}";

	private static string NormalizeKeyPart(string value)
	{
		var chars = value
		    .Where(char.IsLetterOrDigit)
		    .Select(char.ToLowerInvariant)
		    .ToArray();
		return chars.Length == 0 ? "empty" : new string(chars);
	}
}
