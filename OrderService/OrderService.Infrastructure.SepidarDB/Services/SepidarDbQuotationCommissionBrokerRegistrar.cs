using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using OrderService.Domain.Options;
using OrderService.Domain.Ports;
using OrderService.Infrastructure.SepidarDB.Data;
using OrderService.Infrastructure.SepidarDB.Helpers;
using OrderService.Infrastructure.SepidarDB.Models;

namespace OrderService.Infrastructure.SepidarDB.Services;

internal sealed class SepidarDbQuotationCommissionBrokerRegistrar(
	SepidarDbContext context,
	IOptions<QuotationCommissionBrokerOptions> commissionBrokerOptions,
	IOptions<WooQuotationEventOptions> quotationEventOptions,
	SepidarDbWriteCoordinator writeCoordinator) : IQuotationCommissionBrokerRegistrar
{
	private readonly SepidarDbContext _context = context;
	private readonly QuotationCommissionBrokerOptions _commissionBrokerOptions = commissionBrokerOptions.Value;
	private readonly WooQuotationEventOptions _quotationEventOptions = quotationEventOptions.Value;
	private readonly SepidarDbWriteCoordinator _writeCoordinator = writeCoordinator;

	public async Task<bool> RegisterConfiguredBrokerAsync(int quotationRef, CancellationToken cancellationToken)
	{
		if (!_commissionBrokerOptions.Enabled)
		{
			return false;
		}

		if (_context.Database.CurrentTransaction is not null)
		{
			return await RegisterWithinCurrentTransactionAsync(quotationRef, cancellationToken).ConfigureAwait(false);
		}

		var strategy = _context.Database.CreateExecutionStrategy();
		var registered = false;
		await strategy.ExecuteAsync(async () =>
		{
			await using var transaction = await _context.Database
				.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken)
				.ConfigureAwait(false);

			registered = await RegisterWithinCurrentTransactionAsync(quotationRef, cancellationToken)
				.ConfigureAwait(false);
			await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
		}).ConfigureAwait(false);

		return registered;
	}

	private async Task<bool> RegisterWithinCurrentTransactionAsync(
		int quotationRef,
		CancellationToken cancellationToken)
	{
		var quotation = await _context.Quotations
			.SingleOrDefaultAsync(row => row.QuotationId == quotationRef, cancellationToken)
			.ConfigureAwait(false)
			?? throw new InvalidOperationException($"Sepidar quotation '{quotationRef}' was not found for broker registration.");

		// SLS.Quotation has no header description column: read it from the first line.
		var quotationDescription = await _context.QuotationItems
			.AsNoTracking()
			.Where(row => row.QuotationRef == quotationRef)
			.OrderBy(row => row.RowId)
			.Select(row => row.Description)
			.FirstOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false);

		if (!QuotationCommissionBrokerPolicy.ShouldWrite(
				_commissionBrokerOptions,
				quotationDescription,
				_quotationEventOptions.GatewayMarkerKey))
		{
			return false;
		}

		var brokerCode = _commissionBrokerOptions.BrokerPartyCode?.Trim();
		var salePortionPercent = _commissionBrokerOptions.SalePortionPercent;
		ValidateSettings(brokerCode, salePortionPercent);
		var brokerPartyRef = await ResolveBrokerPartyRefAsync(brokerCode!, cancellationToken).ConfigureAwait(false);

		await _writeCoordinator
			.AcquireWriteLockAsync("SepidarDB:SLS.QuotationCommissionBroker", cancellationToken)
			.ConfigureAwait(false);

		var existingRows = await _context.QuotationCommissionBrokers
			.Where(row => row.QuotationRef == quotationRef)
			.ToListAsync(cancellationToken)
			.ConfigureAwait(false);
		if (existingRows.Count > 1 ||
			(existingRows.Count == 1 &&
			 (existingRows[0].PartyRef != brokerPartyRef ||
			  existingRows[0].SalePortionPercent != salePortionPercent)))
		{
			throw new InvalidOperationException(
				$"Sepidar quotation '{quotationRef}' already has a different or ambiguous commission-broker assignment.");
		}

		if (existingRows.Count == 1)
		{
			return true;
		}

		var commissionBrokerId = await _writeCoordinator
			.GetNextIdAsync("SLS.QuotationCommissionBroker", "QuotationCommissionBrokerID", cancellationToken)
			.ConfigureAwait(false);
		_context.QuotationCommissionBrokers.Add(new QuotationCommissionBrokerEntity
		{
			QuotationCommissionBrokerId = commissionBrokerId,
			QuotationRef = quotationRef,
			PartyRef = brokerPartyRef,
			SalePortionPercent = salePortionPercent
		});
		await _context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
		await _writeCoordinator
			.SyncQuotationCommissionBrokerAsync(commissionBrokerId, cancellationToken)
			.ConfigureAwait(false);

		return true;
	}

	private async Task<int> ResolveBrokerPartyRefAsync(string brokerPartyCode, CancellationToken cancellationToken)
	{
		var matchingPartyRefs = await _context.Database
			.SqlQuery<int>($"""
				SELECT party.PartyId AS Value
				FROM GNR.Party AS party
				INNER JOIN ACC.DL AS detailedAccount ON detailedAccount.DLId = party.DLRef
				WHERE detailedAccount.Code = {brokerPartyCode}
				  AND detailedAccount.IsActive = 1
				  AND party.IsBroker = 1
				""")
			.ToListAsync(cancellationToken)
			.ConfigureAwait(false);

		return matchingPartyRefs.Count switch
		{
			1 => matchingPartyRefs[0],
			0 => throw new InvalidOperationException(
				$"No active Sepidar broker party is linked to detailed-account code '{brokerPartyCode}'."),
			_ => throw new InvalidOperationException(
				$"Detailed-account code '{brokerPartyCode}' resolves to multiple active Sepidar broker parties.")
		};
	}

	private static void ValidateSettings(string? brokerCode, decimal salePortionPercent)
	{
		if (string.IsNullOrWhiteSpace(brokerCode))
		{
			throw new InvalidOperationException(
				"Quotation commission broker is enabled for a Woo quotation, but BrokerPartyCode is not configured.");
		}

		if (salePortionPercent <= 0m || salePortionPercent > 100m ||
			salePortionPercent != decimal.Round(salePortionPercent, 2))
		{
			throw new InvalidOperationException(
				"Quotation commission broker SalePortionPercent must be greater than 0 and at most 100, with no more than two decimal places.");
		}
	}
}
