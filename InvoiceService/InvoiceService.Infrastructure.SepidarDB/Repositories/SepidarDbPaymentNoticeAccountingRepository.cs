using BusinessIdExtension.Core;
using ErrorHandling.Core.Exceptions;
using InvoiceService.Domain.Ports;
using InvoiceService.Domain.Accounting;
using InvoiceService.Domain.Policies;
using InvoiceService.Infrastructure.SepidarDB.Data;
using InvoiceService.Infrastructure.SepidarDB.Helpers;
using InvoiceService.Infrastructure.SepidarDB.Models;
using InvoiceService.Infrastructure.SepidarDB.Numbering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;
using System.Data;
using System.Text.RegularExpressions;

namespace InvoiceService.Infrastructure.SepidarDB.Repositories;

internal sealed class SepidarDbPaymentNoticeAccountingRepository(
	SepidarDbContext context,
	ILogger<SepidarDbPaymentNoticeAccountingRepository> logger,
	SepidarDbWriteCoordinator writeCoordinator,
	IOptions<InvoiceAccountingOptions> accountingOptions,
	IOptions<QuotationReceiptFlowOptions> quotationReceiptFlowOptions) : IPaymentNoticeAccountingRepository, IInvoiceAccountingWorkflow
{
	private const string ReceiptGuidPrefix = "corevia-invoice-receipt-";

	private readonly SepidarDbContext _context = context;
	private readonly ILogger<SepidarDbPaymentNoticeAccountingRepository> _logger = logger;
	private readonly SepidarDbWriteCoordinator _writeCoordinator = writeCoordinator;
	private readonly InvoiceAccountingOptions _accountingOptions = accountingOptions.Value;
	private readonly QuotationReceiptFlowOptions _quotationReceiptFlowOptions = quotationReceiptFlowOptions.Value;

	public async Task EnsureInvoiceStageAsync(string invoiceId, CancellationToken cancellationToken)
	{
		var stageMode = _accountingOptions.GetStageMode(InvoiceAccountingStages.InvoiceVoucher);
		if (string.Equals(stageMode, InvoiceAccountingStageModes.Disabled, StringComparison.Ordinal))
		{
			return;
		}

		var invoiceProviderId = ResolveProviderId(invoiceId, SepidarEntityNames.Invoice, "InvalidInvoiceId");
		var strategy = _context.Database.CreateExecutionStrategy();
		await strategy.ExecuteAsync(async () =>
		{
			await using var transaction = await _context.Database
				.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
				.ConfigureAwait(false);
			await _writeCoordinator
				.AcquireWriteLockAsync($"SepidarDB:ACC.Voucher:Invoice:{invoiceProviderId}", cancellationToken)
				.ConfigureAwait(false);

			var invoice = await _context.Invoices
				.FirstOrDefaultAsync(i => i.InvoiceId == invoiceProviderId, cancellationToken)
				.ConfigureAwait(false)
				?? throw new NotFoundException("Invoice", invoiceId);

			if (!string.Equals(stageMode, InvoiceAccountingStageModes.CoreviaManaged, StringComparison.Ordinal))
			{
				EnsureExternalVoucherExists(
					invoice.VoucherRef,
					"Invoice accounting voucher",
					InvoiceAccountingStages.InvoiceVoucher,
					stageMode,
					invoiceProviderId);
				await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
				return;
			}

			if (!invoice.CustomerRef.HasValue || invoice.CustomerRef.Value <= 0)
			{
				throw new BadRequestException("Invoice customer is required before creating the invoice voucher.", "InvoiceCustomerRequired");
			}

			var party = await _context.CustomerParties
				.FirstOrDefaultAsync(p => p.PartyId == invoice.CustomerRef.Value, cancellationToken)
				.ConfigureAwait(false)
				?? throw new NotFoundException("Customer", SepidarBusinessId.Customer(invoice.CustomerRef.Value));
			var amount = ResolveInvoiceAmount(invoice.NetPrice, new PaymentNoticeAccountingApplyRequest("", null, null, 0, 0, null));
			if (amount <= 0)
			{
				throw new BadRequestException("Invoice amount must be positive before creating the invoice voucher.", "InvalidInvoiceAmount");
			}

			await EnsureInvoiceVoucherAsync(invoice, party.PartyId, party.DLRef, amount, cancellationToken).ConfigureAwait(false);
			await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
			await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
		}).ConfigureAwait(false);
	}

	public async Task EnsureReceiptStageAsync(
		string receiptId,
		string invoiceId,
		CancellationToken cancellationToken)
	{
		var stageMode = _accountingOptions.GetStageMode(InvoiceAccountingStages.ReceiptVoucher);
		if (string.Equals(stageMode, InvoiceAccountingStageModes.Disabled, StringComparison.Ordinal))
		{
			return;
		}

		var receiptProviderId = ResolveProviderId(receiptId, SepidarEntityNames.Receipt, "InvalidReceiptId");
		var invoiceProviderId = ResolveProviderId(invoiceId, SepidarEntityNames.Invoice, "InvalidInvoiceId");
		if (_context.Database.CurrentTransaction is not null)
		{
			await EnsureReceiptStageInCurrentTransactionAsync(
				receiptId,
				receiptProviderId,
				invoiceId,
				invoiceProviderId,
				cancellationToken).ConfigureAwait(false);
			return;
		}

		var strategy = _context.Database.CreateExecutionStrategy();
		await strategy.ExecuteAsync(async () =>
		{
			await using var transaction = await _context.Database
				.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
				.ConfigureAwait(false);
			await EnsureReceiptStageInCurrentTransactionAsync(
				receiptId,
				receiptProviderId,
				invoiceId,
				invoiceProviderId,
				cancellationToken).ConfigureAwait(false);
			await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
		}).ConfigureAwait(false);
	}

	private async Task EnsureReceiptStageInCurrentTransactionAsync(
		string receiptId,
		int receiptProviderId,
		string invoiceId,
		int invoiceProviderId,
		CancellationToken cancellationToken)
	{
		var stageMode = _accountingOptions.GetStageMode(InvoiceAccountingStages.ReceiptVoucher);
		await _writeCoordinator
			.AcquireWriteLockAsync($"SepidarDB:ACC.Voucher:Receipt:{receiptProviderId}", cancellationToken)
			.ConfigureAwait(false);

		var receipt = await _context.Receipts
			.FirstOrDefaultAsync(r => r.ReceiptHeaderId == receiptProviderId, cancellationToken)
			.ConfigureAwait(false)
			?? throw new NotFoundException("Receipt", receiptId);
		if (!string.Equals(stageMode, InvoiceAccountingStageModes.CoreviaManaged, StringComparison.Ordinal))
		{
			EnsureExternalVoucherExists(
				receipt.VoucherRef,
				"Receipt accounting voucher",
				InvoiceAccountingStages.ReceiptVoucher,
				stageMode,
				receiptProviderId);
			return;
		}

		var invoice = await _context.Invoices
			.AsNoTracking()
			.FirstOrDefaultAsync(i => i.InvoiceId == invoiceProviderId, cancellationToken)
			.ConfigureAwait(false)
			?? throw new NotFoundException("Invoice", invoiceId);

		if (!_accountingOptions.AllowReceiptBeforeInvoiceVoucher &&
			!string.Equals(_accountingOptions.GetStageMode(InvoiceAccountingStages.InvoiceVoucher), InvoiceAccountingStageModes.Disabled, StringComparison.Ordinal) &&
			!invoice.VoucherRef.HasValue)
		{
			throw new BadRequestException(
				"Receipt voucher requires the invoice accounting voucher to exist first.",
				"InvoiceVoucherRequired");
		}

		if (receipt.VoucherRef.HasValue)
		{
			return;
		}

		var amount = ResolveInvoiceAmount(invoice.NetPrice, new PaymentNoticeAccountingApplyRequest("", null, null, 0, 0, null));
		if (amount <= 0)
		{
			throw new BadRequestException("Invoice amount must be positive before creating the receipt voucher.", "InvalidInvoiceAmount");
		}

		await EnsureReceiptVoucherAsync(receipt, invoice, receipt.DlRef, amount, cancellationToken).ConfigureAwait(false);
		await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
	}

	public async Task EnsureQuotationReceiptStageAsync(
		string receiptId,
		string quotationId,
		string gatewayToken,
		CancellationToken cancellationToken)
	{
		var stageMode = _quotationReceiptFlowOptions.GetStageMode(QuotationReceiptStages.ReceiptVoucher);
		if (string.Equals(stageMode, InvoiceAccountingStageModes.Disabled, StringComparison.Ordinal))
		{
			return;
		}

		if (!_quotationReceiptFlowOptions.TryGetGateway(gatewayToken, out var gateway) || gateway is null)
		{
			throw new BadRequestException(
				$"No valid QuotationReceiptFlow gateway mapping is configured for token '{gatewayToken}'.",
				"QuotationReceiptGatewayNotConfigured");
		}

		var receiptProviderId = ResolveProviderId(receiptId, SepidarEntityNames.Receipt, "InvalidReceiptId");

		if (_context.Database.CurrentTransaction is not null)
		{
			await EnsureQuotationReceiptVoucherInCurrentTransactionAsync(receiptId, receiptProviderId, gateway, cancellationToken)
				.ConfigureAwait(false);
			return;
		}

		var strategy = _context.Database.CreateExecutionStrategy();
		await strategy.ExecuteAsync(async () =>
		{
			await using var transaction = await _context.Database
				.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
				.ConfigureAwait(false);
			await EnsureQuotationReceiptVoucherInCurrentTransactionAsync(receiptId, receiptProviderId, gateway, cancellationToken)
				.ConfigureAwait(false);
			await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
		}).ConfigureAwait(false);
	}

	private async Task EnsureQuotationReceiptVoucherInCurrentTransactionAsync(
		string receiptId,
		int receiptProviderId,
		GatewayReceiptAccountMapping gateway,
		CancellationToken cancellationToken)
	{
		await _writeCoordinator
			.AcquireWriteLockAsync($"SepidarDB:ACC.Voucher:QuotationReceipt:{receiptProviderId}", cancellationToken)
			.ConfigureAwait(false);

		var receipt = await _context.Receipts
			.FirstOrDefaultAsync(r => r.ReceiptHeaderId == receiptProviderId, cancellationToken)
			.ConfigureAwait(false)
			?? throw new NotFoundException("Receipt", receiptId);

		if (receipt.VoucherRef.HasValue)
		{
			return;
		}

		var amount = receipt.ReceiptAmount ?? receipt.TotalAmount;
		if (amount <= 0)
		{
			throw new BadRequestException("Receipt amount must be positive before creating the receipt voucher.", "InvalidReceiptAmount");
		}

		var date = SepidarDocumentDatePolicy.Normalize(receipt.Date);
		var fiscalYearRef = receipt.FiscalYearRef > 0 ? receipt.FiscalYearRef : 1;
		var voucherNumbers = await GetNextVoucherNumbersAsync(fiscalYearRef, date, cancellationToken).ConfigureAwait(false);
		var voucherId = await _writeCoordinator
			.GetNextIdAsync("ACC.Voucher", "VoucherId", cancellationToken)
			.ConfigureAwait(false);
		var voucherItemDebitId = await _writeCoordinator
			.GetNextIdAsync("ACC.VoucherItem", "VoucherItemId", cancellationToken)
			.ConfigureAwait(false);
		var voucherItemCreditId = await _writeCoordinator
			.GetNextIdAsync("ACC.VoucherItem", "VoucherItemId", cancellationToken)
			.ConfigureAwait(false);
		var description = $"بابت رسید پیش‌فاکتور ووکامرس شماره سند {receipt.Number}";

		// Debit/credit accounts come only from this customer's explicit
		// QuotationReceiptFlow gateway mapping - never inferred from an invoice,
		// POS, or bank-account lookup like EnsureReceiptVoucherAsync above does
		// for the invoice/POS path. See docs/specs/woo-quotation-receipt-flow.md.
		await _context.Database.ExecuteSqlInterpolatedAsync($"""
			INSERT INTO ACC.Voucher
				(VoucherId, Number, Date, ReferenceNumber, SecondaryNumber, IsMerged, State, Type,
				 FiscalYearRef, MergedIssuerSystem, Description, Description_En, Version, Creator,
				 CreationDate, LastModifier, LastModificationDate, DailyNumber, IssuerSystem)
			VALUES
				({voucherId}, {voucherNumbers.Number}, {date}, {voucherNumbers.ReferenceNumber}, NULL, 0, 1, 2,
				 {fiscalYearRef}, NULL, {description}, {description}, 1, 1,
				 {DateTime.Now}, 1, {DateTime.Now}, {voucherNumbers.DailyNumber}, 0)
			""", cancellationToken).ConfigureAwait(false);

		await _context.Database.ExecuteSqlInterpolatedAsync($"""
			INSERT INTO ACC.VoucherItem
				(VoucherItemId, VoucherRef, RowNumber, AccountSLRef, DLRef, Debit, Credit,
				 CurrencyRef, CurrencyRate, CurrencyDebit, CurrencyCredit, TrackingNumber,
				 TrackingDate, IssuerEntityName, IssuerEntityRef, Description, Description_En, Version)
			VALUES
				({voucherItemDebitId}, {voucherId}, 1, {gateway.DebitAccountSLRef}, {gateway.DebitDLRef}, {amount}, 0,
				 NULL, NULL, NULL, NULL, NULL, NULL, 'Corevia.InvoiceService', {receipt.ReceiptHeaderId},
				 {description}, {description}, 1),
				({voucherItemCreditId}, {voucherId}, 2, {gateway.CreditAccountSLRef}, {gateway.CreditDLRef}, 0, {amount},
				 NULL, NULL, NULL, NULL, NULL, NULL, 'Corevia.InvoiceService', {receipt.ReceiptHeaderId},
				 {description}, {description}, 1)
			""", cancellationToken).ConfigureAwait(false);

		// Same fix as SepidarDbReceiptRepository.CreateBasedOnQuotationAsync: AccountSlRef is the
		// receipt's credit SL code, not a bank account id.
		receipt.AccountSlRef = gateway.CreditAccountSLRef;
		receipt.VoucherRef = voucherId;
		await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
	}

	public async Task<PaymentNoticeAccountingApplyResult> ApplyApprovedPaymentNoticeAsync(
		PaymentNoticeAccountingApplyRequest request,
		CancellationToken cancellationToken)
	{
		var deductionMode = _accountingOptions.GetStageMode(InvoiceAccountingStages.DetailedAccountDeduction);
		if (string.Equals(deductionMode, InvoiceAccountingStageModes.Disabled, StringComparison.Ordinal) ||
			_accountingOptions.IsExternallyManaged(InvoiceAccountingStages.DetailedAccountDeduction))
		{
			_logger.LogInformation(
				"Detailed account deduction skipped because stage mode is {StageMode}. ReceiptId={ReceiptId}, InvoiceId={InvoiceId}",
				deductionMode,
				request.ReceiptId,
				request.InvoiceId);
			return new PaymentNoticeAccountingApplyResult(
				false,
				request.InvoiceId,
				null,
				null,
				null,
				0,
				true,
				deductionMode);
		}

		var receiptProviderId = ResolveProviderId(request.ReceiptId, SepidarEntityNames.Receipt, "InvalidReceiptId");
		var requestedInvoiceProviderId = TryResolveProviderId(request.InvoiceId, SepidarEntityNames.Invoice);
		var strategy = _context.Database.CreateExecutionStrategy();
		PaymentNoticeAccountingApplyResult result = null!;

		await EnsureApplicationTableAsync(cancellationToken).ConfigureAwait(false);

		await strategy.ExecuteAsync(async () =>
		{
			await using var transaction = await _context.Database
				.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
				.ConfigureAwait(false);

			await _writeCoordinator
				.AcquireWriteLockAsync($"SepidarDB:GNR.Party.CustomerRemaining:Receipt:{receiptProviderId}", cancellationToken)
				.ConfigureAwait(false);

			var existingApplication = await _context.PaymentNoticeAccountingApplications
				.AsNoTracking()
				.FirstOrDefaultAsync(a => a.ReceiptHeaderRef == receiptProviderId, cancellationToken)
				.ConfigureAwait(false);

			if (existingApplication is not null)
			{
				var existingReceipt = await _context.Receipts
					.FirstOrDefaultAsync(r => r.ReceiptHeaderId == receiptProviderId, cancellationToken)
					.ConfigureAwait(false);
				var existingInvoice = await _context.Invoices
					.AsNoTracking()
					.FirstOrDefaultAsync(i => i.InvoiceId == existingApplication.InvoiceRef, cancellationToken)
					.ConfigureAwait(false);
				if (existingReceipt is not null && existingInvoice is not null)
				{
					await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
				}

				result = new PaymentNoticeAccountingApplyResult(
					false,
					SepidarBusinessId.Invoice(existingApplication.InvoiceRef),
					SepidarBusinessId.Customer(existingApplication.CustomerPartyRef),
					existingApplication.CustomerPartyRef,
					existingApplication.CustomerDlRef,
					existingApplication.Amount);

				await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
				return;
			}

			var receipt = await _context.Receipts
				.FirstOrDefaultAsync(r => r.ReceiptHeaderId == receiptProviderId, cancellationToken)
				.ConfigureAwait(false)
				?? throw new NotFoundException("Receipt", request.ReceiptId);

			var invoiceProviderId = requestedInvoiceProviderId
				?? TryResolveInvoiceRefFromReceipt(receipt);

			if (!invoiceProviderId.HasValue &&
				TryResolveInvoiceNumberFromReceipt(receipt) is { } invoiceNumber)
			{
				invoiceProviderId = await _context.Invoices
					.AsNoTracking()
					.Where(i => i.Number == invoiceNumber)
					.Select(i => (int?)i.InvoiceId)
					.FirstOrDefaultAsync(cancellationToken)
					.ConfigureAwait(false);
			}

			if (!invoiceProviderId.HasValue)
			{
				throw new BadRequestException(
					"Approved payment notice cannot be tied to an invoice.",
					"PaymentNoticeInvoiceNotResolved");
			}

			var resolvedInvoiceProviderId = invoiceProviderId.Value;

			var invoice = await _context.Invoices
				.AsNoTracking()
				.FirstOrDefaultAsync(i => i.InvoiceId == resolvedInvoiceProviderId, cancellationToken)
				.ConfigureAwait(false)
				?? throw new NotFoundException("Invoice", SepidarBusinessId.Invoice(resolvedInvoiceProviderId));

			if (!invoice.CustomerRef.HasValue || invoice.CustomerRef.Value <= 0)
			{
				throw new BadRequestException(
					"Invoice customer is required before applying approved payment notice accounting.",
					"InvoiceCustomerRequired");
			}

			var party = await _context.CustomerParties
				.FirstOrDefaultAsync(p => p.PartyId == invoice.CustomerRef.Value, cancellationToken)
				.ConfigureAwait(false)
				?? throw new NotFoundException("Customer", SepidarBusinessId.Customer(invoice.CustomerRef.Value));

			var amount = ResolveInvoiceAmount(invoice.NetPrice, request);
			if (amount <= 0)
			{
				throw new BadRequestException(
					"Invoice amount must be positive before applying approved payment notice accounting.",
					"InvalidInvoiceAmount");
			}

			EnsurePaymentNoticePrerequisites(invoice, receipt, resolvedInvoiceProviderId, receiptProviderId);

			var currentRemaining = party.CustomerRemaining ?? 0;
			party.CustomerRemaining = currentRemaining - amount;
			party.Version += 1;
			party.LastModifier = 1;
			party.LastModificationDate = DateTime.Now;

			_context.PaymentNoticeAccountingApplications.Add(new PaymentNoticeAccountingApplicationEntity
			{
				ReceiptHeaderRef = receiptProviderId,
				InvoiceRef = resolvedInvoiceProviderId,
				CustomerPartyRef = party.PartyId,
				CustomerDlRef = party.DLRef,
				Amount = amount,
				EventId = TrimEventId(request.EventId),
				AppliedAt = request.ApprovedAt ?? DateTime.Now
			});

			await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
			await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

			result = new PaymentNoticeAccountingApplyResult(
				true,
				SepidarBusinessId.Invoice(resolvedInvoiceProviderId),
				SepidarBusinessId.Customer(party.PartyId),
				party.PartyId,
				party.DLRef,
				amount);

			_logger.LogInformation(
				"Applied approved payment notice accounting. ReceiptHeaderId={ReceiptHeaderId}, InvoiceId={InvoiceId}, CustomerPartyRef={CustomerPartyRef}, DLRef={DLRef}, Amount={Amount}",
				receiptProviderId,
				resolvedInvoiceProviderId,
				party.PartyId,
				party.DLRef,
				amount);
		}).ConfigureAwait(false);

		return result;
	}

	private void EnsurePaymentNoticePrerequisites(
		InvoiceEntity invoice,
		ReceiptEntity receipt,
		int invoiceProviderId,
		int receiptProviderId)
	{
		var paymentNoticeMode = _accountingOptions.GetStageMode(InvoiceAccountingStages.PaymentNotice);
		if (string.Equals(paymentNoticeMode, InvoiceAccountingStageModes.Disabled, StringComparison.Ordinal))
		{
			throw new BadRequestException(
				"Payment notice stage is not enabled for this customer.",
				"PaymentNoticeStageDisabled");
		}

		var invoiceVoucherMode = _accountingOptions.GetStageMode(InvoiceAccountingStages.InvoiceVoucher);
		if (!_accountingOptions.AllowReceiptBeforeInvoiceVoucher &&
			!string.Equals(invoiceVoucherMode, InvoiceAccountingStageModes.Disabled, StringComparison.Ordinal) &&
			!invoice.VoucherRef.HasValue)
		{
			EnsureExternalVoucherExists(
				invoice.VoucherRef,
				"Invoice accounting voucher",
				InvoiceAccountingStages.InvoiceVoucher,
				invoiceVoucherMode,
					invoiceProviderId);
		}

		var receiptVoucherMode = _accountingOptions.GetStageMode(InvoiceAccountingStages.ReceiptVoucher);
		if (string.Equals(receiptVoucherMode, InvoiceAccountingStageModes.Disabled, StringComparison.Ordinal) || !receipt.VoucherRef.HasValue)
		{
			if (string.Equals(receiptVoucherMode, InvoiceAccountingStageModes.Disabled, StringComparison.Ordinal))
			{
				throw new BadRequestException(
					"Payment notice requires the receipt accounting voucher stage to be enabled.",
					"ReceiptVoucherStageDisabled");
			}

			EnsureExternalVoucherExists(
				receipt.VoucherRef,
				"Receipt accounting voucher",
				InvoiceAccountingStages.ReceiptVoucher,
				receiptVoucherMode,
				receiptProviderId);
		}
	}

	private static void EnsureExternalVoucherExists(
		int? voucherRef,
		string documentName,
		string stage,
		string stageMode,
		int entityId)
	{
		if (voucherRef.HasValue && voucherRef.Value > 0)
		{
			return;
		}

		if (string.Equals(stageMode, InvoiceAccountingStageModes.ExternalRequiredWait, StringComparison.Ordinal))
		{
			throw new ExternalServiceException(
				$"{documentName} is not available yet for external stage '{stage}' (entity {entityId}).",
				errorCode: "ExternalAccountingPrerequisitePending");
		}

		if (string.Equals(stageMode, InvoiceAccountingStageModes.CoreviaManaged, StringComparison.Ordinal))
		{
			throw new BadRequestException(
				$"{documentName} is required before stage '{stage}' can continue (entity {entityId}).",
				$"{stage}Required");
		}

		throw new BadRequestException(
			$"{documentName} is required because stage '{stage}' is externally managed (entity {entityId}).",
			"ExternalAccountingPrerequisiteRequired");
	}

	private async Task EnsureApplicationTableAsync(CancellationToken cancellationToken)
	{
		await _context.Database.ExecuteSqlRawAsync("""
			IF SCHEMA_ID(N'Corevia') IS NULL
				EXEC(N'CREATE SCHEMA Corevia');

			IF OBJECT_ID(N'Corevia.InvoicePaymentNoticeAccountingApplied', N'U') IS NULL
			BEGIN
				CREATE TABLE Corevia.InvoicePaymentNoticeAccountingApplied
				(
					ReceiptHeaderRef int NOT NULL,
					InvoiceRef int NOT NULL,
					CustomerPartyRef int NOT NULL,
					CustomerDlRef int NOT NULL,
					Amount decimal(19, 4) NOT NULL,
					EventId nvarchar(100) NULL,
					AppliedAt datetime NOT NULL,
					CONSTRAINT PK_Corevia_InvoicePaymentNoticeAccountingApplied PRIMARY KEY (ReceiptHeaderRef)
				);
			END;
			""", cancellationToken).ConfigureAwait(false);
	}

	private async Task EnsureReceiptVoucherAsync(
		ReceiptEntity receipt,
		InvoiceEntity invoice,
		int customerDlRef,
		decimal amount,
		CancellationToken cancellationToken)
	{
		if (receipt.VoucherRef.HasValue)
		{
			return;
		}

		var receivableAccountSlRef = invoice.SLRef.GetValueOrDefault();
		if (receivableAccountSlRef <= 0)
		{
			throw new BadRequestException(
				"Invoice receivable account is required before creating the receipt voucher.",
				"InvoiceAccountRequired");
		}

		var posRef = await _context.ReceiptPosPayments
			.AsNoTracking()
			.Where(p => p.ReceiptHeaderRef == receipt.ReceiptHeaderId)
			.Select(p => (int?)p.PosRef)
			.FirstOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false);
		var bankAccountRef = posRef.HasValue
			? null
			: await _context.ReceiptDrafts
				.AsNoTracking()
				.Where(d => d.ReceiptHeaderRef == receipt.ReceiptHeaderId && d.BankAccountRef.HasValue)
				.Select(d => d.BankAccountRef)
				.FirstOrDefaultAsync(cancellationToken)
				.ConfigureAwait(false);
		var depositAccountSlRef = posRef.HasValue
			? await ResolvePosAccountSlRefAsync(posRef.Value, cancellationToken).ConfigureAwait(false)
			: bankAccountRef.HasValue
				? await ResolveBankAccountSlRefAsync(bankAccountRef.Value, cancellationToken).ConfigureAwait(false)
				: receivableAccountSlRef;
		var depositDlRef = posRef.HasValue
			? await ResolvePosDlRefAsync(posRef.Value, cancellationToken).ConfigureAwait(false)
			: bankAccountRef.HasValue
				? await ResolveBankAccountDlRefAsync(bankAccountRef.Value, cancellationToken).ConfigureAwait(false)
				: throw new BadRequestException(
					"A POS or bank-account detailed account is required before creating the receipt voucher.",
					"ReceiptDepositDlNotResolved");
		var date = SepidarDocumentDatePolicy.Normalize(receipt.Date);
		var fiscalYearRef = invoice.FiscalYearRef.GetValueOrDefault(receipt.FiscalYearRef);
		if (fiscalYearRef <= 0)
		{
			fiscalYearRef = 1;
		}
		var voucherNumbers = await GetNextVoucherNumbersAsync(fiscalYearRef, date, cancellationToken).ConfigureAwait(false);

		var voucherId = await _writeCoordinator
			.GetNextIdAsync("ACC.Voucher", "VoucherId", cancellationToken)
			.ConfigureAwait(false);
		var voucherItemDebitId = await _writeCoordinator
			.GetNextIdAsync("ACC.VoucherItem", "VoucherItemId", cancellationToken)
			.ConfigureAwait(false);
		var voucherItemCreditId = await _writeCoordinator
			.GetNextIdAsync("ACC.VoucherItem", "VoucherItemId", cancellationToken)
			.ConfigureAwait(false);
		var description = $"بابت رسید دریافت فاکتور به شماره {invoice.Number?.ToString() ?? invoice.InvoiceId.ToString()}";

		await _context.Database.ExecuteSqlInterpolatedAsync($"""
			INSERT INTO ACC.Voucher
				(VoucherId, Number, Date, ReferenceNumber, SecondaryNumber, IsMerged, State, Type,
				 FiscalYearRef, MergedIssuerSystem, Description, Description_En, Version, Creator,
				 CreationDate, LastModifier, LastModificationDate, DailyNumber, IssuerSystem)
			VALUES
				({voucherId}, {voucherNumbers.Number}, {date}, {voucherNumbers.ReferenceNumber}, NULL, 0, 1, 2,
				 {fiscalYearRef}, NULL, {description}, {description}, 1, 1,
				 {DateTime.Now}, 1, {DateTime.Now}, {voucherNumbers.DailyNumber}, 0)
			""", cancellationToken).ConfigureAwait(false);

		await _context.Database.ExecuteSqlInterpolatedAsync($"""
			INSERT INTO ACC.VoucherItem
				(VoucherItemId, VoucherRef, RowNumber, AccountSLRef, DLRef, Debit, Credit,
				 CurrencyRef, CurrencyRate, CurrencyDebit, CurrencyCredit, TrackingNumber,
				 TrackingDate, IssuerEntityName, IssuerEntityRef, Description, Description_En, Version)
			VALUES
				({voucherItemDebitId}, {voucherId}, 1, {depositAccountSlRef}, {depositDlRef}, {amount}, 0,
				 NULL, NULL, NULL, NULL, NULL, NULL, 'Corevia.InvoiceService', {receipt.ReceiptHeaderId},
				 {description}, {description}, 1),
				({voucherItemCreditId}, {voucherId}, 2, {receivableAccountSlRef}, {customerDlRef}, 0, {amount},
				 NULL, NULL, NULL, NULL, NULL, NULL, 'Corevia.InvoiceService', {receipt.ReceiptHeaderId},
				 {description}, {description}, 1)
			""", cancellationToken).ConfigureAwait(false);

		// The header's AccountSlRef is the voucher's credit-side (receivable) ledger, the same rule
		// CreateBasedOnQuotationAsync follows. Using the POS/bank deposit ledger here made the receipt
		// post to the card-reader balance (107) instead of trade receivables (117) when the customer
		// re-issued vouchers from the receipts.
		receipt.AccountSlRef = receivableAccountSlRef;
		receipt.VoucherRef = voucherId;
	}

	private async Task<int> ResolvePosAccountSlRefAsync(int posRef, CancellationToken cancellationToken)
	{
		// Sepidar stores the POS ledger mapping on the accounting voucher side,
		// while RPA.Pos stores the POS detailed account. Select the POS ledger
		// from native receipts for this exact POS whose debit detail matches the
		// POS detail. Do not derive it from BankAccountRef: that can resolve to a
		// general bank-account ledger (for example 111005) instead of the POS
		// ledger (for example 111007).
		var accountSlRef = await _context.Database
			.SqlQuery<int?>($"""
				SELECT TOP 1 vi.AccountSLRef AS Value
				FROM RPA.ReceiptPos rp
				INNER JOIN RPA.ReceiptHeader rh ON rh.ReceiptHeaderId = rp.ReceiptHeaderRef
				INNER JOIN ACC.VoucherItem vi ON vi.VoucherRef = rh.VoucherRef
				INNER JOIN RPA.Pos p ON p.PosId = rp.PosRef
				WHERE rp.PosRef = {posRef}
				  AND vi.RowNumber = 1
				  AND vi.DLRef = p.DlRef
				  AND vi.Debit > 0
				GROUP BY vi.AccountSLRef
				ORDER BY COUNT(*) DESC, MAX(rh.ReceiptHeaderId) DESC
				""")
			.SingleOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false);

		return accountSlRef.GetValueOrDefault() > 0
			? accountSlRef.Value
			: throw new BadRequestException(
				$"No POS ledger mapping was found for POS {posRef}.",
				"PosAccountSlNotResolved");
	}

	private async Task<int> ResolvePosDlRefAsync(int posRef, CancellationToken cancellationToken)
	{
		var dlRef = await _context.Database
			.SqlQuery<int?>($"SELECT DlRef AS Value FROM RPA.Pos WHERE PosId = {posRef}")
			.SingleOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false);

		return dlRef.GetValueOrDefault() > 0
			? dlRef.Value
			: throw new BadRequestException(
				$"No detailed account mapping was found for POS {posRef}.",
				"PosDlNotResolved");
	}

	private async Task<int> ResolveBankAccountSlRefAsync(int bankAccountRef, CancellationToken cancellationToken)
	{
		var accountSlRef = await _context.Database
			.SqlQuery<int?>($"""
				SELECT TOP 1 rh.AccountSlRef AS Value
				FROM RPA.ReceiptDraft rd
				INNER JOIN RPA.ReceiptHeader rh ON rh.ReceiptHeaderId = rd.ReceiptHeaderRef
				WHERE rd.BankAccountRef = {bankAccountRef} AND rh.AccountSlRef IS NOT NULL
				ORDER BY rh.ReceiptHeaderId DESC
				""")
			.SingleOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false);

		return accountSlRef.GetValueOrDefault() > 0
			? accountSlRef.Value
			: throw new BadRequestException(
				$"No Sepidar bank account ledger mapping was found for bank account {bankAccountRef}.",
				"BankAccountSlNotResolved");
	}

	private async Task<int> ResolveBankAccountDlRefAsync(int bankAccountRef, CancellationToken cancellationToken)
	{
		var dlRef = await _context.Database
			.SqlQuery<int?>($"SELECT DlRef AS Value FROM RPA.BankAccount WHERE BankAccountId = {bankAccountRef}")
			.SingleOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false);

		return dlRef.GetValueOrDefault() > 0
			? dlRef.Value
			: throw new BadRequestException(
				$"No detailed account mapping was found for bank account {bankAccountRef}.",
				"BankAccountDlNotResolved");
	}

	private async Task EnsureInvoiceVoucherAsync(
		InvoiceEntity invoice,
		int customerPartyRef,
		int customerDlRef,
		decimal amount,
		CancellationToken cancellationToken)
	{
		if (invoice.VoucherRef.HasValue)
		{
			return;
		}

		var receivableAccountSlRef = invoice.SLRef.GetValueOrDefault();
		if (receivableAccountSlRef <= 0)
		{
			throw new BadRequestException(
				"Invoice account is required before creating the invoice voucher.",
				"InvoiceAccountRequired");
		}

		var salesAccountSlRef = await _context.Database
			.SqlQuery<int?>($"SELECT TOP 1 COALESCE(PartSalesSLRef, ServiceSalesSLRef) AS Value FROM SLS.SaleType WHERE SaleTypeId = {invoice.SaleTypeRef}")
			.SingleOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false) ?? receivableAccountSlRef;

		var date = SepidarDocumentDatePolicy.Normalize(invoice.Date ?? DateTime.Now);
		var fiscalYearRef = invoice.FiscalYearRef.GetValueOrDefault();
		if (fiscalYearRef <= 0)
		{
			fiscalYearRef = await _context.Database
				.SqlQuery<int>($"SELECT TOP 1 FiscalYearId AS Value FROM FMK.FiscalYear WHERE StartDate <= {date} AND EndDate >= {date} AND Status = 1 ORDER BY FiscalYearId DESC")
				.SingleOrDefaultAsync(cancellationToken)
				.ConfigureAwait(false);
		}
		if (fiscalYearRef <= 0)
		{
			throw new BadRequestException("Active fiscal year could not be resolved for the invoice.", "FiscalYearRequired");
		}
		var voucherNumbers = await GetNextVoucherNumbersAsync(fiscalYearRef, date, cancellationToken).ConfigureAwait(false);
		var voucherId = await _writeCoordinator
			.GetNextIdAsync("ACC.Voucher", "VoucherId", cancellationToken)
			.ConfigureAwait(false);
		var debitItemId = await _writeCoordinator
			.GetNextIdAsync("ACC.VoucherItem", "VoucherItemId", cancellationToken)
			.ConfigureAwait(false);
		var creditItemId = await _writeCoordinator
			.GetNextIdAsync("ACC.VoucherItem", "VoucherItemId", cancellationToken)
			.ConfigureAwait(false);

		var description = $"Corevia sale invoice {invoice.Number?.ToString() ?? invoice.InvoiceId.ToString()}";
		await _context.Database.ExecuteSqlInterpolatedAsync($"""
			INSERT INTO ACC.Voucher
				(VoucherId, Number, Date, ReferenceNumber, SecondaryNumber, IsMerged, State, Type,
				 FiscalYearRef, MergedIssuerSystem, Description, Description_En, Version, Creator,
				 CreationDate, LastModifier, LastModificationDate, DailyNumber, IssuerSystem)
			VALUES
				({voucherId}, {voucherNumbers.Number}, {date}, {voucherNumbers.ReferenceNumber}, NULL, 0, 1, 2, {fiscalYearRef}, NULL,
				 {description}, {description}, 1, 1, {DateTime.Now}, 1, {DateTime.Now}, {voucherNumbers.DailyNumber}, 0)
			""", cancellationToken).ConfigureAwait(false);

		await _context.Database.ExecuteSqlInterpolatedAsync($"""
			INSERT INTO ACC.VoucherItem
				(VoucherItemId, VoucherRef, RowNumber, AccountSLRef, DLRef, Debit, Credit,
				 CurrencyRef, CurrencyRate, CurrencyDebit, CurrencyCredit, TrackingNumber,
				 TrackingDate, IssuerEntityName, IssuerEntityRef, Description, Description_En, Version)
			VALUES
				({debitItemId}, {voucherId}, 1, {receivableAccountSlRef}, {customerDlRef}, {amount}, 0,
				 NULL, NULL, NULL, NULL, NULL, NULL, 'Corevia.InvoiceService', {invoice.InvoiceId},
				 {description}, {description}, 1),
				({creditItemId}, {voucherId}, 2, {salesAccountSlRef}, NULL, 0, {amount}, NULL, NULL,
				 NULL, NULL, NULL, NULL, 'Corevia.InvoiceService', {invoice.InvoiceId}, {description},
				 {description}, 1)
			""", cancellationToken).ConfigureAwait(false);

		await _context.Database.ExecuteSqlInterpolatedAsync($"""
			UPDATE SLS.Invoice
			SET VoucherRef = {voucherId}, Version = Version + 1, LastModifier = 1,
				LastModificationDate = GETDATE()
			WHERE InvoiceId = {invoice.InvoiceId} AND VoucherRef IS NULL;
			""", cancellationToken).ConfigureAwait(false);

		var party = await _context.CustomerParties
			.FirstOrDefaultAsync(p => p.PartyId == customerPartyRef, cancellationToken)
			.ConfigureAwait(false);
		if (party is not null)
		{
			party.CustomerRemaining = (party.CustomerRemaining ?? 0) + amount;
			party.Version += 1;
			party.LastModifier = 1;
			party.LastModificationDate = DateTime.Now;
		}
	}

	private async Task<SepidarVoucherNumbers> GetNextVoucherNumbersAsync(
		int fiscalYearRef,
		DateTime date,
		CancellationToken cancellationToken)
	{
		await _writeCoordinator
			.AcquireWriteLockAsync($"SepidarDB:ACC.Voucher:Numbering:FiscalYear:{fiscalYearRef}", cancellationToken)
			.ConfigureAwait(false);

		var nextDay = date.Date.AddDays(1);
		var currentNumberMaximum = await _context.Database
			.SqlQuery<int>($"SELECT COALESCE(MAX(Number), 0) AS Value FROM ACC.Voucher WITH (UPDLOCK, HOLDLOCK) WHERE FiscalYearRef = {fiscalYearRef}")
			.SingleAsync(cancellationToken)
			.ConfigureAwait(false);
		var currentReferenceNumberMaximum = await _context.Database
			.SqlQuery<int>($"SELECT COALESCE(MAX(ReferenceNumber), 0) AS Value FROM ACC.Voucher WITH (UPDLOCK, HOLDLOCK) WHERE FiscalYearRef = {fiscalYearRef}")
			.SingleAsync(cancellationToken)
			.ConfigureAwait(false);
		var currentDailyNumberMaximum = await _context.Database
			.SqlQuery<int>($"SELECT COALESCE(MAX(DailyNumber), 0) AS Value FROM ACC.Voucher WITH (UPDLOCK, HOLDLOCK) WHERE FiscalYearRef = {fiscalYearRef} AND Date >= {date.Date} AND Date < {nextDay}")
			.SingleAsync(cancellationToken)
			.ConfigureAwait(false);

		return SepidarDocumentNumbering.NextVoucherNumbers(
			currentNumberMaximum,
			currentReferenceNumberMaximum,
			currentDailyNumberMaximum);
	}

	private static int ResolveProviderId(string businessId, string entityName, string errorCode)
		=> TryResolveProviderId(businessId, entityName)
		?? throw new BadRequestException($"Invalid {entityName} business ID.", errorCode);

	private static int? TryResolveProviderId(string? businessId, string entityName)
		=> string.IsNullOrWhiteSpace(businessId)
			? null
			: BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, entityName, businessId);

	private static int? TryResolveInvoiceRefFromReceipt(ReceiptEntity receipt)
	{
		if (string.IsNullOrWhiteSpace(receipt.Guid))
		{
			return null;
		}

		var rawInvoiceId = receipt.Guid.StartsWith(ReceiptGuidPrefix, StringComparison.OrdinalIgnoreCase)
			? receipt.Guid[ReceiptGuidPrefix.Length..]
			: null;
		return int.TryParse(rawInvoiceId, out var invoiceId) && invoiceId > 0 ? invoiceId : null;
	}

	private static int? TryResolveInvoiceNumberFromReceipt(ReceiptEntity receipt)
	{
		var description = receipt.Description ?? string.Empty;
		var match = Regex.Match(
			description,
			@"(?:approved\s+invoice|invoice\s+(?:to\s+)?(?:number)?|فاکتور\s+(?:به\s+)?شماره)\s*[:#]?\s*(\d+)",
			RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
		return match.Success && int.TryParse(match.Groups[1].Value, out var parsed) && parsed > 0
			? parsed
			: null;
	}

	private static decimal ResolveInvoiceAmount(double? invoiceNetPrice, PaymentNoticeAccountingApplyRequest request)
	{
		if (invoiceNetPrice.HasValue && invoiceNetPrice.Value > 0)
		{
			return Convert.ToDecimal(invoiceNetPrice.Value);
		}

		if (request.ReceiptAmount > 0)
		{
			return request.ReceiptAmount;
		}

		return request.TotalAmount;
	}

	private static string? TrimEventId(string? eventId)
		=> string.IsNullOrWhiteSpace(eventId)
			? null
			: eventId.Length <= 100 ? eventId : eventId[..100];
}
