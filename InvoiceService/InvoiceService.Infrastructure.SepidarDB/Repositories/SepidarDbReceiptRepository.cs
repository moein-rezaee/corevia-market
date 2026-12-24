using BusinessIdExtension.Core;
using ErrorHandling.Core.Exceptions;
using InvoiceService.Domain.Accounting;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using InvoiceService.Domain.Policies;
using InvoiceService.Domain.ValueObjects;
using InvoiceService.Infrastructure.SepidarDB.Data;
using InvoiceService.Infrastructure.SepidarDB.Mappers;
using InvoiceService.Infrastructure.SepidarDB.Models;
using InvoiceService.Infrastructure.SepidarDB.Numbering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;
using System.Data;
using System.Security.Cryptography;
using System.Text;

namespace InvoiceService.Infrastructure.SepidarDB.Repositories;

internal sealed class SepidarDbReceiptRepository(
	SepidarDbContext context,
	ILogger<SepidarDbReceiptRepository> logger,
	SepidarDbWriteCoordinator writeCoordinator,
	IInvoiceAccountingWorkflow accountingWorkflow,
	IOptions<QuotationReceiptFlowOptions> quotationReceiptFlowOptions) : IReceiptRepository
{
	private readonly SepidarDbContext _context = context;
	private readonly ILogger<SepidarDbReceiptRepository> _logger = logger;
	private readonly SepidarDbWriteCoordinator _writeCoordinator = writeCoordinator;
	private readonly IInvoiceAccountingWorkflow _accountingWorkflow = accountingWorkflow;
	private readonly QuotationReceiptFlowOptions _quotationReceiptFlowOptions = quotationReceiptFlowOptions.Value;

	public async Task<Receipt> CreateBasedOnInvoiceAsync(Receipt receipt, CancellationToken cancellationToken)
	{
		var invoiceProviderId = ResolveInvoiceRef(receipt.InvoiceId);
		var strategy = _context.Database.CreateExecutionStrategy();
		ReceiptEntity createdOrExisting = null!;

		await strategy.ExecuteAsync(async () =>
		{
			await using var transaction = await _context.Database
				.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
				.ConfigureAwait(false);

			await _writeCoordinator
				.AcquireWriteLockAsync($"SepidarDB:RPA.ReceiptHeader:Invoice:{invoiceProviderId}", cancellationToken)
				.ConfigureAwait(false);

			var receiptGuid = ReceiptIdempotencyKey.ForInvoice(invoiceProviderId);
			var existing = await _context.Receipts
				.Include(r => r.Drafts)
				.FirstOrDefaultAsync(r => r.Guid == receiptGuid, cancellationToken)
				.ConfigureAwait(false);

			if (existing is not null)
			{
				if (receipt.SettleInvoiceRemainder)
				{
					var existingInvoice = await _context.Invoices
						.AsNoTracking()
						.FirstOrDefaultAsync(i => i.InvoiceId == invoiceProviderId, cancellationToken)
						.ConfigureAwait(false)
						?? throw new NotFoundException("Invoice", receipt.InvoiceId);
					await _writeCoordinator
						.AcquireWriteLockAsync($"SepidarDB:RPA.PartyAccountSettlement:Invoice:{invoiceProviderId}", cancellationToken)
						.ConfigureAwait(false);
					await EnsureInvoiceRemainderSettlementInCurrentTransactionAsync(
						invoiceProviderId,
						existingInvoice,
						existing,
						receipt.IssueApprovedOnCreate,
						receipt.ReceiptStateRef,
						cancellationToken).ConfigureAwait(false);
				}

				createdOrExisting = existing;
				await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
				_logger.LogInformation(
					"Skipped duplicate Sepidar receipt creation for invoice {InvoiceId}; existing ReceiptHeaderId={ReceiptHeaderId}",
					receipt.InvoiceId,
					existing.ReceiptHeaderId);
				return;
			}

			var invoice = await _context.Invoices
				.AsNoTracking()
				.FirstOrDefaultAsync(i => i.InvoiceId == invoiceProviderId, cancellationToken)
				.ConfigureAwait(false)
				?? throw new NotFoundException("Invoice", receipt.InvoiceId);

			var now = DateTime.Now;
			var amount = Convert.ToDecimal(invoice.NetPrice ?? 0);
			var rate = Convert.ToDecimal(invoice.Rate ?? 1);
			var fiscalYearRef = invoice.FiscalYearRef
				?? await ResolveFiscalYearRefAsync(invoice.Date, cancellationToken).ConfigureAwait(false);
			var receiptId = await _writeCoordinator
				.GetNextIdAsync("RPA.ReceiptHeader", "ReceiptHeaderId", cancellationToken)
				.ConfigureAwait(false);
			var receiptNumber = await GetNextReceiptNumberAsync(fiscalYearRef, cancellationToken).ConfigureAwait(false);
			var dlRef = await ResolveCustomerDlRefAsync(invoice.CustomerRef, cancellationToken).ConfigureAwait(false);

			var entity = new ReceiptEntity
			{
				ReceiptHeaderId = receiptId,
				Type = 1,
				DlRef = dlRef,
				Number = receiptNumber,
				CurrencyRef = invoice.CurrencyRef ?? 1,
				Guid = receiptGuid,
				Date = SepidarDocumentDatePolicy.Normalize(receipt.Date),
				Description = NormalizeDescription(receipt.Description, invoice.Number),
				Discount = Convert.ToDecimal(receipt.Discount),
				TotalAmount = amount,
				ItemType = 8,
				State = receipt.ReceiptStateRef,
				// Sepidar's receipt list treats CreatorForm as a numeric legacy form
				// reference even though the physical column is nvarchar. Keep the
				// same numeric sentinel used by native Sepidar receipts.
				CreatorForm = "0",
				Creator = 1,
				CreationDate = now,
				LastModifier = 1,
				LastModificationDate = now,
				Version = 1,
				Rate = rate,
				AmountInBaseCurrency = 0,
				FiscalYearRef = fiscalYearRef,
				TotalAmountInBaseCurrency = amount,
				// Native receipts persist zero here; NULL causes the Sepidar receipt
				// list's typed DataTable to fail while materializing the row.
				Amount = 0,
				ReceiptAmount = amount
			};

			if (receipt.PosRef.HasValue)
			{
				var posId = await _writeCoordinator
					.GetNextIdAsync("RPA.ReceiptPos", "ReceiptPosId", cancellationToken)
					.ConfigureAwait(false);

				entity.PosPayments.Add(new ReceiptPosEntity
				{
					ReceiptPosId = posId,
					PosRef = receipt.PosRef.Value,
					Amount = amount,
					State = 0,
					Version = 1,
					ReceiptHeaderRef = receiptId,
					HeaderNumber = receiptNumber,
					HeaderDate = entity.Date,
					CurrencyRef = entity.CurrencyRef,
					Rate = entity.Rate,
					AmountInBaseCurrency = amount
				});
			}

			var draftNumber = 1;
			foreach (var draft in receipt.Drafts)
			{
				var draftId = await _writeCoordinator
					.GetNextIdAsync("RPA.ReceiptDraft", "ReceiptDraftId", cancellationToken)
					.ConfigureAwait(false);
				var draftAmount = draft.Amount > 0 ? draft.Amount : amount;

				entity.Drafts.Add(new ReceiptDraftEntity
				{
					ReceiptDraftId = draftId,
					ReceiptHeaderRef = receiptId,
					Date = SepidarDocumentDatePolicy.Normalize(draft.Date == default ? entity.Date : draft.Date),
					Description = NormalizeDescription(draft.Description, invoice.Number),
					Number = string.IsNullOrWhiteSpace(draft.Number)
						? BuildDraftNumber(invoice.Number, draftNumber++)
						: draft.Number,
					BankAccountRef = ResolveBankAccountRef(draft.BankAccountId),
					Amount = draftAmount,
					Version = 1,
					HeaderNumber = receiptNumber,
					HeaderDate = entity.Date,
					CurrencyRef = entity.CurrencyRef,
					Rate = entity.Rate,
					AmountInBaseCurrency = draftAmount
				});
			}

			if (entity.Drafts.Count == 0 && entity.PosPayments.Count == 0)
			{
				throw new BadRequestException("Receipt must contain at least one payment draft.", "ReceiptDraftRequired");
			}

			_context.Receipts.Add(entity);
			await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
			await _accountingWorkflow
				.EnsureReceiptStageAsync(
					BusinessIdGenerator.ToBusinessId(ProviderNames.Sepidar, SepidarEntityNames.Receipt, receiptId),
					receipt.InvoiceId,
					cancellationToken)
				.ConfigureAwait(false);
			if (receipt.SettleInvoiceRemainder)
			{
				await _writeCoordinator
					.AcquireWriteLockAsync($"SepidarDB:RPA.PartyAccountSettlement:Invoice:{invoiceProviderId}", cancellationToken)
					.ConfigureAwait(false);
				await EnsureInvoiceRemainderSettlementInCurrentTransactionAsync(
					invoiceProviderId,
					invoice,
					entity,
					receipt.IssueApprovedOnCreate,
					receipt.ReceiptStateRef,
					cancellationToken).ConfigureAwait(false);
			}
			await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

			createdOrExisting = entity;
			_logger.LogInformation(
				"Created Sepidar receipt {ReceiptId} for approved invoice {InvoiceId}",
				entity.ReceiptHeaderId,
				receipt.InvoiceId);
		}).ConfigureAwait(false);

		return ReceiptMapper.ToDomain(createdOrExisting);
	}

	private async Task EnsureInvoiceRemainderSettlementInCurrentTransactionAsync(
		int invoiceProviderId,
		InvoiceEntity invoice,
		ReceiptEntity receipt,
		bool requestedApprovedReceipt,
		int expectedReceiptState,
		CancellationToken cancellationToken)
	{
		var receiptProviderId = receipt.ReceiptHeaderId;
		if (!requestedApprovedReceipt || expectedReceiptState <= 0 || receipt.State != expectedReceiptState)
		{
			throw new InvalidOperationException(
				$"Receipt {receiptProviderId} is not in the configured approved state; invoice settlement was not written.");
		}

		var expectedGuid = ReceiptIdempotencyKey.ForInvoice(invoiceProviderId);
		if (!string.Equals(receipt.Guid, expectedGuid, StringComparison.OrdinalIgnoreCase))
		{
			throw new InvalidOperationException(
				$"Receipt {receiptProviderId} is not the Corevia idempotent receipt for invoice {invoiceProviderId}; invoice settlement was not written.");
		}

		if (!invoice.CustomerRef.HasValue || invoice.CustomerRef.Value <= 0)
		{
			throw new InvalidOperationException($"Invoice {invoiceProviderId} has no customer party for settlement.");
		}

		var customerDlRef = await ResolveCustomerDlRefAsync(invoice.CustomerRef, cancellationToken).ConfigureAwait(false);
		if (receipt.DlRef != customerDlRef)
		{
			throw new InvalidOperationException(
				$"Receipt {receiptProviderId} customer detail does not match invoice {invoiceProviderId}; invoice settlement was not written.");
		}

		var amount = receipt.ReceiptAmount ?? receipt.TotalAmount;
		var invoiceAmount = Convert.ToDecimal(invoice.NetPrice ?? 0d);
		if (amount <= 0 || invoiceAmount <= 0 || amount != invoiceAmount)
		{
			throw new InvalidOperationException(
				$"Receipt {receiptProviderId} amount does not exactly match invoice {invoiceProviderId}; invoice settlement was not written.");
		}

		var existingHeaderCount = await _context.Database
			.SqlQuery<int>($"""
				SELECT COUNT(DISTINCT PartyAccountSettlementRef) AS Value
				FROM RPA.PartyAccountSettlementItem WITH (UPDLOCK, HOLDLOCK)
				WHERE CreditEntityType = 23 AND CreditEntityRef = {receiptProviderId}
				""")
			.SingleAsync(cancellationToken)
			.ConfigureAwait(false);

		if (existingHeaderCount > 1)
		{
			throw new InvalidOperationException(
				$"Receipt {receiptProviderId} is linked to multiple party-account settlements; no additional settlement was written.");
		}

		if (existingHeaderCount == 1)
		{
			var existingHeaderId = await _context.Database
				.SqlQuery<int>($"""
					SELECT MIN(PartyAccountSettlementRef) AS Value
					FROM RPA.PartyAccountSettlementItem WITH (UPDLOCK, HOLDLOCK)
					WHERE CreditEntityType = 23 AND CreditEntityRef = {receiptProviderId}
					""")
				.SingleAsync(cancellationToken)
				.ConfigureAwait(false);

			var headerMatches = await _context.Database
				.SqlQuery<int>($"""
					SELECT COUNT(*) AS Value
					FROM RPA.PartyAccountSettlement WITH (UPDLOCK, HOLDLOCK)
					WHERE PartyAccountSettlementID = {existingHeaderId}
					  AND PartyRef = {invoice.CustomerRef.Value}
					  AND PartyAccountSettlementType = 1
					  AND CurrencyRef = {receipt.CurrencyRef}
					  AND FiscalYearRef = {receipt.FiscalYearRef}
					""")
				.SingleAsync(cancellationToken)
				.ConfigureAwait(false);
			var itemsMatch = await _context.Database
				.SqlQuery<int>($"""
					SELECT CASE WHEN COUNT(*) = 2
					  AND SUM(CASE WHEN DebitEntityType = 1 AND DebitEntityRef = {invoiceProviderId}
					                   AND CreditEntityType IS NULL AND CreditEntityRef IS NULL AND Amount = {amount}
					              THEN 1 ELSE 0 END) = 1
					  AND SUM(CASE WHEN CreditEntityType = 23 AND CreditEntityRef = {receiptProviderId}
					                   AND DebitEntityType IS NULL AND DebitEntityRef IS NULL AND Amount = {amount}
					              THEN 1 ELSE 0 END) = 1
					  THEN 1 ELSE 0 END AS Value
					FROM RPA.PartyAccountSettlementItem WITH (UPDLOCK, HOLDLOCK)
					WHERE PartyAccountSettlementRef = {existingHeaderId}
					""")
				.SingleAsync(cancellationToken)
				.ConfigureAwait(false);

			if (headerMatches != 1 || itemsMatch != 1)
			{
				throw new InvalidOperationException(
					$"Existing settlement {existingHeaderId} for receipt {receiptProviderId} does not match the expected invoice/receipt pair; no rows were changed.");
			}

			_logger.LogInformation(
				"Invoice {InvoiceId} already has the expected remainder settlement {SettlementId} for receipt {ReceiptId}",
				invoiceProviderId,
				existingHeaderId,
				receiptProviderId);
			return;
		}

		var remainingAmount = await _context.Database
			.SqlQuery<decimal>($"SELECT RemainingAmount AS Value FROM SLS.fnInvoiceRemaining() WHERE InvoiceId = {invoiceProviderId}")
			.SingleOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false);
		if (remainingAmount != amount)
		{
			throw new InvalidOperationException(
				$"Invoice {invoiceProviderId} remaining amount does not exactly match receipt {receiptProviderId}; expected {amount}, found {remainingAmount}. No settlement rows were written.");
		}

		var fiscalYearRef = receipt.FiscalYearRef > 0
			? receipt.FiscalYearRef
			: invoice.FiscalYearRef ?? await ResolveFiscalYearRefAsync(invoice.Date, cancellationToken).ConfigureAwait(false);
		await _writeCoordinator
			.AcquireWriteLockAsync($"SepidarDB:RPA.PartyAccountSettlement:Numbering:FiscalYear:{fiscalYearRef}", cancellationToken)
			.ConfigureAwait(false);
		var currentMaximum = await _context.Database
			.SqlQuery<int>($"""
				SELECT COALESCE(MAX(Number), 0) AS Value
				FROM RPA.PartyAccountSettlement WITH (UPDLOCK, HOLDLOCK)
				WHERE FiscalYearRef = {fiscalYearRef}
				""")
			.SingleAsync(cancellationToken)
			.ConfigureAwait(false);
		var nextNumber = SepidarDocumentNumbering.NextNumber(currentMaximum);

		var settlementId = await _writeCoordinator
			.GetNextIdAsync("RPA.PartyAccountSettlement", "PartyAccountSettlementID", cancellationToken)
			.ConfigureAwait(false);
		var invoiceItemId = await _writeCoordinator
			.GetNextIdAsync("RPA.PartyAccountSettlementItem", "PartyAccountSettlementItemID", cancellationToken)
			.ConfigureAwait(false);
		var receiptItemId = await _writeCoordinator
			.GetNextIdAsync("RPA.PartyAccountSettlementItem", "PartyAccountSettlementItemID", cancellationToken)
			.ConfigureAwait(false);
		var now = DateTime.Now;
		var date = SepidarDocumentDatePolicy.Normalize(receipt.Date);
		var description = $"بابت تسویه مانده فاکتور شماره {invoice.Number?.ToString() ?? invoiceProviderId.ToString()} از محل رسید دریافت شماره {receipt.Number}";

		await _context.Database.ExecuteSqlInterpolatedAsync($"""
			INSERT INTO RPA.PartyAccountSettlement
				(PartyAccountSettlementID, Number, Date, State, PartyRef, PartyAccountSettlementType,
				 CurrencyRef, Rate, Description, FiscalYearRef, VoucherRef, CreatorForm, Creator,
				 CreationDate, LastModifier, LastModificationDate, Version)
			VALUES
				({settlementId}, {nextNumber}, {date}, 1, {invoice.CustomerRef.Value}, 1,
				 {receipt.CurrencyRef}, {receipt.Rate}, {description}, {fiscalYearRef}, NULL, N'1',
				 {receipt.Creator ?? 1}, {now}, {receipt.LastModifier ?? receipt.Creator ?? 1}, {now}, 1)
			""", cancellationToken)
			.ConfigureAwait(false);

		await _context.Database.ExecuteSqlInterpolatedAsync($"""
			INSERT INTO RPA.PartyAccountSettlementItem
				(PartyAccountSettlementItemID, PartyAccountSettlementRef, CurrencyRef, Amount,
				 DebitEntityType, DebitEntityRef, CreditEntityType, CreditEntityRef, IsSettled)
			VALUES
				({invoiceItemId}, {settlementId}, {receipt.CurrencyRef}, {amount}, 1, {invoiceProviderId}, NULL, NULL, 0),
				({receiptItemId}, {settlementId}, {receipt.CurrencyRef}, {amount}, NULL, NULL, 23, {receiptProviderId}, 0)
			""", cancellationToken)
			.ConfigureAwait(false);

		_logger.LogInformation(
			"Created Sepidar invoice remainder settlement {SettlementId} for invoice {InvoiceId} and receipt {ReceiptId}",
			settlementId,
			invoiceProviderId,
			receiptProviderId);
	}

	private static int ResolveInvoiceRef(string invoiceId)
		=> BusinessIdExtension.Core.BusinessIdGenerator.TryGetProviderId(
			ProviderNames.Sepidar,
			SepidarEntityNames.Invoice,
			invoiceId)
		?? throw new BadRequestException("Invalid invoice business ID.", "InvalidInvoiceId");

	private static int ResolveBankAccountRef(string bankAccountId)
		=> BusinessIdExtension.Core.BusinessIdGenerator.TryGetProviderId(
			ProviderNames.Sepidar,
			SepidarEntityNames.BankAccount,
			bankAccountId)
		?? throw new BadRequestException("Invalid bank account business ID.", "InvalidBankAccountId");

	private static string NormalizeDescription(string? description, int? invoiceNumber)
		=> string.IsNullOrWhiteSpace(description)
			? $"بابت فاکتور به شماره {invoiceNumber?.ToString() ?? "نامشخص"}"
			: description;

	private static string BuildDraftNumber(int? invoiceNumber, int sequence)
		=> invoiceNumber.HasValue
			? $"INV-{invoiceNumber.Value}-{sequence}"
			: $"INV-{Guid.NewGuid():N}"[..20];

	private async Task<int> ResolveCustomerDlRefAsync(int? customerPartyRef, CancellationToken cancellationToken)
	{
		if (!customerPartyRef.HasValue)
		{
			throw new BadRequestException("Invoice customer party is required for receipt creation.", "InvoiceCustomerRequired");
		}

		var dlRef = await _context.Database
			.SqlQuery<int>($"SELECT DLRef AS Value FROM GNR.Party WHERE PartyId = {customerPartyRef.Value}")
			.SingleOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false);

		return dlRef > 0
			? dlRef
			: throw new BadRequestException("Invoice customer DL could not be resolved.", "InvoiceCustomerDlNotResolved");
	}

	private async Task<int> ResolveFiscalYearRefAsync(DateTime? invoiceDate, CancellationToken cancellationToken)
	{
		var date = invoiceDate ?? DateTime.Now;
		var fiscalYearRef = await _context.Database
			.SqlQuery<int>($"SELECT TOP 1 FiscalYearId AS Value FROM FMK.FiscalYear WHERE StartDate <= {date} AND EndDate >= {date} ORDER BY FiscalYearId DESC")
			.SingleOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false);

		return fiscalYearRef > 0 ? fiscalYearRef : 1;
	}

	public async Task<Receipt> CreateBasedOnQuotationAsync(QuotationReceipt request, CancellationToken cancellationToken)
	{
		if (!_quotationReceiptFlowOptions.TryGetGateway(request.GatewayToken, out var gateway) || gateway is null)
		{
			throw new BadRequestException(
				$"No valid QuotationReceiptFlow gateway mapping is configured for token '{request.GatewayToken}'.",
				"QuotationReceiptGatewayNotConfigured");
		}

		var quotationProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Quotation, request.QuotationId)
			?? throw new BadRequestException("Invalid quotation business ID.", "InvalidQuotationId");

		var strategy = _context.Database.CreateExecutionStrategy();
		ReceiptEntity createdOrExisting = null!;

		await strategy.ExecuteAsync(async () =>
		{
			await using var transaction = await _context.Database
				.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
				.ConfigureAwait(false);

			await _writeCoordinator
				.AcquireWriteLockAsync($"SepidarDB:RPA.ReceiptHeader:Quotation:{quotationProviderId}", cancellationToken)
				.ConfigureAwait(false);

			var receiptGuid = ReceiptIdempotencyKey.ForQuotation(quotationProviderId);
			var existing = await _context.Receipts
				.Include(r => r.Drafts)
				.FirstOrDefaultAsync(r => r.Guid == receiptGuid, cancellationToken)
				.ConfigureAwait(false);

			if (existing is not null)
			{
				createdOrExisting = existing;
				await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
				_logger.LogInformation(
					"Skipped duplicate Sepidar receipt creation for quotation {QuotationId}; existing ReceiptHeaderId={ReceiptHeaderId}",
					request.QuotationId,
					existing.ReceiptHeaderId);
				return;
			}

			var quotation = await _context.Quotations
				.AsNoTracking()
				.FirstOrDefaultAsync(q => q.QuotationId == quotationProviderId, cancellationToken)
				.ConfigureAwait(false)
				?? throw new NotFoundException("Quotation", request.QuotationId);

			var now = DateTime.Now;
			var fiscalYearRef = quotation.FiscalYearRef;
			var receiptId = await _writeCoordinator
				.GetNextIdAsync("RPA.ReceiptHeader", "ReceiptHeaderId", cancellationToken)
				.ConfigureAwait(false);
			var receiptNumber = await GetNextReceiptNumberAsync(fiscalYearRef, cancellationToken).ConfigureAwait(false);
			var amount = quotation.NetPriceInBaseCurrency > 0 ? quotation.NetPriceInBaseCurrency : quotation.Price;
			if (amount <= 0)
			{
				throw new BadRequestException("Quotation amount must be positive before creating a receipt.", "InvalidQuotationAmount");
			}

			var dlRef = await ResolveCustomerDlRefAsync(quotation.CustomerPartyRef, cancellationToken).ConfigureAwait(false);

			var entity = new ReceiptEntity
			{
				ReceiptHeaderId = receiptId,
				Type = 1,
				DlRef = dlRef,
				Number = receiptNumber,
				CurrencyRef = quotation.CurrencyRef,
				Guid = receiptGuid,
				Date = SepidarDocumentDatePolicy.Normalize(now),
				Description = $"بابت پیش‌فاکتور ووکامرس به شماره {quotation.Number}",
				Discount = 0,
				TotalAmount = amount,
				ItemType = 8,
				State = _quotationReceiptFlowOptions.ReceiptStateRef,
				CreatorForm = "0",
				Creator = 1,
				CreationDate = now,
				LastModifier = 1,
				LastModificationDate = now,
				Version = 1,
				Rate = quotation.Rate > 0 ? quotation.Rate : 1,
				AmountInBaseCurrency = 0,
				FiscalYearRef = fiscalYearRef,
				TotalAmountInBaseCurrency = amount,
				Amount = 0,
				ReceiptAmount = amount,
				// Confirmed against ItPaj's real Quotation#3052/Receipt#6082 sample: the header's
				// AccountSlRef always equals the voucher's credit-side AccountSLRef, not a bank
				// account id - it is not "where the money sits", it is the credit SL code.
				AccountSlRef = gateway.CreditAccountSLRef
			};

			var registrationMode = gateway.ResolveRegistrationMode(_quotationReceiptFlowOptions.DefaultPaymentRegistrationMode);
			if (registrationMode == QuotationReceiptPaymentRegistrationModes.ReceiptPos)
			{
				if (gateway.PosRef is not > 0)
				{
					throw new BadRequestException(
						$"PosRef is required for gateway '{request.GatewayToken}' when PaymentRegistrationMode is ReceiptPos.",
						"QuotationReceiptGatewayPosRefRequired");
				}

				var posId = await _writeCoordinator
					.GetNextIdAsync("RPA.ReceiptPos", "ReceiptPosId", cancellationToken)
					.ConfigureAwait(false);

				entity.PosPayments.Add(new ReceiptPosEntity
				{
					ReceiptPosId = posId,
					PosRef = gateway.PosRef.Value,
					Amount = amount,
					State = 0,
					Version = 1,
					ReceiptHeaderRef = receiptId,
					HeaderNumber = receiptNumber,
					HeaderDate = entity.Date,
					CurrencyRef = entity.CurrencyRef,
					Rate = entity.Rate,
					AmountInBaseCurrency = amount,
					TrackingCode = string.IsNullOrWhiteSpace(request.TransactionId) ? null : request.TransactionId.Trim()
				});
			}
			else
			{
				if (gateway.BankAccountRef is not > 0)
				{
					throw new BadRequestException(
						$"BankAccountRef is required for gateway '{request.GatewayToken}' when PaymentRegistrationMode is ReceiptDraft.",
						"QuotationReceiptGatewayBankAccountRefRequired");
				}

				var draftId = await _writeCoordinator
					.GetNextIdAsync("RPA.ReceiptDraft", "ReceiptDraftId", cancellationToken)
					.ConfigureAwait(false);

				entity.Drafts.Add(new ReceiptDraftEntity
				{
					ReceiptDraftId = draftId,
					ReceiptHeaderRef = receiptId,
					Date = entity.Date,
					Description = entity.Description,
					Number = $"WOO-{quotation.Number}",
					BankAccountRef = gateway.BankAccountRef.Value,
					Amount = amount,
					Version = 1,
					HeaderNumber = receiptNumber,
					HeaderDate = entity.Date,
					CurrencyRef = entity.CurrencyRef,
					Rate = entity.Rate,
					AmountInBaseCurrency = amount
				});
			}

			_context.Receipts.Add(entity);
			await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
			await _accountingWorkflow
				.EnsureQuotationReceiptStageAsync(
					BusinessIdGenerator.ToBusinessId(ProviderNames.Sepidar, SepidarEntityNames.Receipt, receiptId),
					request.QuotationId,
					request.GatewayToken,
					cancellationToken)
				.ConfigureAwait(false);
			await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

			createdOrExisting = entity;
			_logger.LogInformation(
				"Created Sepidar receipt {ReceiptId} for Woo quotation {QuotationId}",
				entity.ReceiptHeaderId,
				request.QuotationId);
		}).ConfigureAwait(false);

		return ReceiptMapper.ToDomain(createdOrExisting);
	}

	public async Task<Receipt?> GetByQuotationIdAsync(string quotationId, CancellationToken cancellationToken)
	{
		var quotationProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Quotation, quotationId);
		if (!quotationProviderId.HasValue)
		{
			return null;
		}

		var receiptGuid = ReceiptIdempotencyKey.ForQuotation(quotationProviderId.Value);
		var entity = await _context.Receipts
			.AsNoTracking()
			.Include(r => r.Drafts)
			.FirstOrDefaultAsync(r => r.Guid == receiptGuid, cancellationToken)
			.ConfigureAwait(false);

		return entity is null ? null : ReceiptMapper.ToDomain(entity);
	}

	/// <summary>
	/// Real implementation (docs/specs/sepidardb-provider-development-roadmap.md,
	/// Item A) of the generic no-document-reference receipt writer, following
	/// the same proven pattern as CreateBasedOnInvoiceAsync above (serializable
	/// transaction, write lock, FMK.spGetNextId, dedup via a deterministic
	/// Guid checked before insert). Unlike that path there is no invoice or
	/// quotation to read amount/customer/currency/fiscal-year from, so every
	/// one of those comes directly off the caller's <see cref="Receipt"/> -
	/// this is the generic building block other flows may build on, not a
	/// specific business flow itself (see this file's docs cross-link note
	/// in the class-level scope of sepidardb-provider-development-roadmap.md).
	/// </summary>
	public async Task<Receipt> CreateStandaloneAsync(Receipt receipt, CancellationToken cancellationToken)
	{
		if (string.IsNullOrWhiteSpace(receipt.IdempotencyKey))
		{
			throw new BadRequestException("IdempotencyKey is required for a standalone receipt.", "ReceiptIdempotencyKeyRequired");
		}

		var customerProviderId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Customer, receipt.CustomerId ?? string.Empty)
			?? throw new BadRequestException("Invalid customer business ID.", "InvalidCustomerId");

		var currencyRef = string.IsNullOrWhiteSpace(receipt.CurrencyId)
			? 1
			: BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Currency, receipt.CurrencyId)
				?? throw new BadRequestException("Invalid currency business ID.", "InvalidCurrencyId");

		var strategy = _context.Database.CreateExecutionStrategy();
		ReceiptEntity createdOrExisting = null!;

		await strategy.ExecuteAsync(async () =>
		{
			await using var transaction = await _context.Database
				.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
				.ConfigureAwait(false);

			await _writeCoordinator
				.AcquireWriteLockAsync($"SepidarDB:RPA.ReceiptHeader:Standalone:{customerProviderId}", cancellationToken)
				.ConfigureAwait(false);

			var receiptGuid = ReceiptIdempotencyKey.ForStandalone(customerProviderId, receipt.IdempotencyKey);
			var existing = await _context.Receipts
				.Include(r => r.Drafts)
				.FirstOrDefaultAsync(r => r.Guid == receiptGuid, cancellationToken)
				.ConfigureAwait(false);

			if (existing is not null)
			{
				createdOrExisting = existing;
				await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
				_logger.LogInformation(
					"Skipped duplicate standalone Sepidar receipt creation for customer {CustomerId}, IdempotencyKey={IdempotencyKey}; existing ReceiptHeaderId={ReceiptHeaderId}",
					receipt.CustomerId,
					receipt.IdempotencyKey,
					existing.ReceiptHeaderId);
				return;
			}

			if (receipt.Drafts.Count == 0)
			{
				throw new BadRequestException("Receipt must contain at least one payment draft.", "ReceiptDraftRequired");
			}

			var amount = receipt.Drafts.Sum(d => d.Amount);
			if (amount <= 0)
			{
				throw new BadRequestException("Receipt total amount must be positive.", "InvalidReceiptAmount");
			}

			var now = DateTime.Now;
			var fiscalYearRef = await ResolveFiscalYearRefAsync(receipt.Date, cancellationToken).ConfigureAwait(false);
			var receiptId = await _writeCoordinator
				.GetNextIdAsync("RPA.ReceiptHeader", "ReceiptHeaderId", cancellationToken)
				.ConfigureAwait(false);
			var receiptNumber = await GetNextReceiptNumberAsync(fiscalYearRef, cancellationToken).ConfigureAwait(false);
			var dlRef = await ResolveCustomerDlRefAsync(customerProviderId, cancellationToken).ConfigureAwait(false);

			var entity = new ReceiptEntity
			{
				ReceiptHeaderId = receiptId,
				Type = 1,
				DlRef = dlRef,
				Number = receiptNumber,
				CurrencyRef = currencyRef,
				Guid = receiptGuid,
				Date = SepidarDocumentDatePolicy.Normalize(receipt.Date),
				Description = string.IsNullOrWhiteSpace(receipt.Description) ? "رسید مستقل" : receipt.Description,
				Discount = Convert.ToDecimal(receipt.Discount),
				TotalAmount = amount,
				ItemType = 8,
				State = receipt.ReceiptStateRef,
				CreatorForm = "0",
				Creator = 1,
				CreationDate = now,
				LastModifier = 1,
				LastModificationDate = now,
				Version = 1,
				Rate = 1,
				AmountInBaseCurrency = 0,
				FiscalYearRef = fiscalYearRef,
				TotalAmountInBaseCurrency = amount,
				Amount = 0,
				ReceiptAmount = amount
			};

			if (receipt.PosRef.HasValue)
			{
				var posId = await _writeCoordinator
					.GetNextIdAsync("RPA.ReceiptPos", "ReceiptPosId", cancellationToken)
					.ConfigureAwait(false);

				entity.PosPayments.Add(new ReceiptPosEntity
				{
					ReceiptPosId = posId,
					PosRef = receipt.PosRef.Value,
					Amount = amount,
					State = 0,
					Version = 1,
					ReceiptHeaderRef = receiptId,
					HeaderNumber = receiptNumber,
					HeaderDate = entity.Date,
					CurrencyRef = entity.CurrencyRef,
					Rate = entity.Rate,
					AmountInBaseCurrency = amount
				});
			}

			var draftNumber = 1;
			foreach (var draft in receipt.Drafts)
			{
				var draftId = await _writeCoordinator
					.GetNextIdAsync("RPA.ReceiptDraft", "ReceiptDraftId", cancellationToken)
					.ConfigureAwait(false);
				var draftAmount = draft.Amount > 0 ? draft.Amount : amount;

				entity.Drafts.Add(new ReceiptDraftEntity
				{
					ReceiptDraftId = draftId,
					ReceiptHeaderRef = receiptId,
					Date = SepidarDocumentDatePolicy.Normalize(draft.Date == default ? entity.Date : draft.Date),
					Description = string.IsNullOrWhiteSpace(draft.Description) ? entity.Description : draft.Description,
					Number = string.IsNullOrWhiteSpace(draft.Number)
						? $"STANDALONE-{receiptNumber}-{draftNumber++}"
						: draft.Number,
					BankAccountRef = ResolveBankAccountRef(draft.BankAccountId),
					Amount = draftAmount,
					Version = 1,
					HeaderNumber = receiptNumber,
					HeaderDate = entity.Date,
					CurrencyRef = entity.CurrencyRef,
					Rate = entity.Rate,
					AmountInBaseCurrency = draftAmount
				});
			}

			_context.Receipts.Add(entity);
			await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

			// No accounting continuation for a standalone receipt unless the
			// caller also supplied a real invoice reference - there is no
			// dedicated "standalone" accounting stage, and EnsureReceiptStageAsync
			// requires a resolvable InvoiceId, so calling it unconditionally
			// here would throw for the common (no-invoice) case.
			if (!string.IsNullOrWhiteSpace(receipt.InvoiceId))
			{
				await _accountingWorkflow
					.EnsureReceiptStageAsync(
						BusinessIdGenerator.ToBusinessId(ProviderNames.Sepidar, SepidarEntityNames.Receipt, receiptId),
						receipt.InvoiceId,
						cancellationToken)
					.ConfigureAwait(false);
			}

			await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

			createdOrExisting = entity;
			_logger.LogInformation(
				"Created standalone Sepidar receipt {ReceiptId} for customer {CustomerId}",
				entity.ReceiptHeaderId,
				receipt.CustomerId);
		}).ConfigureAwait(false);

		return ReceiptMapper.ToDomain(createdOrExisting);
	}

	private async Task<int> GetNextReceiptNumberAsync(int fiscalYearRef, CancellationToken cancellationToken)
	{
		await _writeCoordinator
			.AcquireWriteLockAsync($"SepidarDB:RPA.ReceiptHeader:Numbering:FiscalYear:{fiscalYearRef}", cancellationToken)
			.ConfigureAwait(false);

		var currentMaximum = await _context.Database
			.SqlQuery<int>($"SELECT COALESCE(MAX(Number), 0) AS Value FROM RPA.ReceiptHeader WITH (UPDLOCK, HOLDLOCK) WHERE FiscalYearRef = {fiscalYearRef}")
			.SingleAsync(cancellationToken)
			.ConfigureAwait(false);

		return SepidarDocumentNumbering.NextNumber(currentMaximum);
	}
}
