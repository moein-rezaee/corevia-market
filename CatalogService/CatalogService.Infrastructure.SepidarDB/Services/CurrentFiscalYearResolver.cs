using CatalogService.Infrastructure.SepidarDB.Data;
using CatalogService.Infrastructure.SepidarDB.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace CatalogService.Infrastructure.SepidarDB.Services;

internal interface ICurrentFiscalYearResolver
{
	Task<FiscalYearEntity?> ResolveAsync(CancellationToken cancellationToken);
}

internal sealed class CurrentFiscalYearResolver(
	SepidarDbContext context,
	ILogger<CurrentFiscalYearResolver> logger) : ICurrentFiscalYearResolver
{
	private readonly SepidarDbContext _context = context;
	private readonly ILogger<CurrentFiscalYearResolver> _logger = logger;

	public async Task<FiscalYearEntity?> ResolveAsync(CancellationToken cancellationToken)
	{
		var today = DateTime.Today;

		var fiscalYear = await _context.FiscalYears
			.AsNoTracking()
			.Where(year => year.StartDate.Date <= today && year.EndDate.Date >= today)
			.OrderByDescending(year => year.Status == 1)
			.ThenByDescending(year => year.StartDate)
			.FirstOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false);

		if (fiscalYear is not null)
		{
			return fiscalYear;
		}

		fiscalYear = await _context.FiscalYears
			.AsNoTracking()
			.Where(year => year.Status == 1)
			.OrderByDescending(year => year.StartDate)
			.FirstOrDefaultAsync(cancellationToken)
			.ConfigureAwait(false);

		if (fiscalYear is null)
		{
			_logger.LogWarning("Current Sepidar fiscal year could not be resolved from FMK.FiscalYear.");
		}
		else
		{
			_logger.LogWarning(
				"Current Sepidar fiscal year was resolved by active status fallback: {FiscalYearId} ({Title}).",
				fiscalYear.FiscalYearId,
				fiscalYear.Title);
		}

		return fiscalYear;
	}
}
