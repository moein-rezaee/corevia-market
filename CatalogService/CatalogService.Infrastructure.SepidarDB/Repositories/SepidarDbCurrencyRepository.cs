using BusinessIdExtension.Core;
using CatalogService.Domain.Common;
using CatalogService.Domain.Entities;
using CatalogService.Domain.Ports;
using CatalogService.Infrastructure.SepidarDB.Data;
using CatalogService.Infrastructure.SepidarDB.Mappers;
using CatalogService.Infrastructure.SepidarDB.Resilience;
using ErrorHandling.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace CatalogService.Infrastructure.SepidarDB.Repositories;

internal sealed class SepidarDbCurrencyRepository : ICurrencyRepository
{
	private readonly SepidarDbContext _context;
	private readonly SepidarDbOptions _options;
	private readonly ISepidarDbRetryPolicy _retryPolicy;
	private readonly ILogger<SepidarDbCurrencyRepository> _logger;

	public SepidarDbCurrencyRepository(
		SepidarDbContext context,
		IOptions<SepidarDbOptions> options,
		ISepidarDbRetryPolicy retryPolicy,
		ILogger<SepidarDbCurrencyRepository> logger)
	{
		_context = context;
		_options = options.Value;
		_retryPolicy = retryPolicy;
		_logger = logger;
	}

	public async Task<IReadOnlyCollection<Currency>> GetAllAsync(CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var entities = await _context.Currencies
				.OrderBy(c => c.CurrencyId)
				.ToListAsync(token);

			return CurrencyMapper.ToDomain(entities);
		}, "SepidarDbCurrencyRepository.GetAll", cancellationToken);
	}

	public async Task<PagedResult<Currency>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var query = _context.Currencies.OrderBy(c => c.CurrencyId);

			var totalCount = await query.CountAsync(token);

			var entities = await query
				.Skip((pageNumber - 1) * pageSize)
				.Take(pageSize)
				.ToListAsync(token);

			var currencies = CurrencyMapper.ToDomain(entities);

			return new PagedResult<Currency>(currencies, pageNumber, pageSize, totalCount);
		}, "SepidarDbCurrencyRepository.GetPaged", cancellationToken);
	}

	public async Task<Currency?> GetByIdAsync(string id, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Currency, id);
			if (providerId is null)
			{
				return null;
			}

			var entity = await _context.Currencies
				.Where(c => c.CurrencyId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				return null;
			}

			return CurrencyMapper.ToDomain(entity);
		}, "SepidarDbCurrencyRepository.GetById", cancellationToken);
	}

	public async Task<Currency> CreateAsync(Currency currency, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var entity = new Models.CurrencyEntity
			{
				Title = currency.Title,
				ExchangeUnit = 1,
				PrecisionCount = 0
			};

			_context.Currencies.Add(entity);
			await _context.SaveChangesAsync(token);

			return CurrencyMapper.ToDomain(entity);
		}, "SepidarDbCurrencyRepository.Create", cancellationToken);
	}

	public async Task<Currency> UpdateAsync(string id, Currency currency, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Currency, id);
			if (providerId is null)
			{
				throw new NotFoundException("Currency", id);
			}

			var entity = await _context.Currencies
				.Where(c => c.CurrencyId == providerId.Value)
				.FirstOrDefaultAsync(token);
			if (entity is null)
			{
				throw new NotFoundException("Currency", id);
			}

			entity.Title = currency.Title;

			await _context.SaveChangesAsync(token);
			return CurrencyMapper.ToDomain(entity);
		}, "SepidarDbCurrencyRepository.Update", cancellationToken);
	}

	public async Task DeleteAsync(string id, CancellationToken cancellationToken)
	{
		await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Currency, id);
			if (providerId is null)
			{
				throw new NotFoundException("Currency", id);
			}

			var entity = await _context.Currencies
				.Where(c => c.CurrencyId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				throw new NotFoundException("Currency", id);
			}

			_context.Currencies.Remove(entity);
			await _context.SaveChangesAsync(token);
		}, "SepidarDbCurrencyRepository.Delete", cancellationToken);
	}
}
