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

internal sealed class SepidarDbStockRepository : IStockRepository
{
	private readonly SepidarDbContext _context;
	private readonly SepidarDbOptions _options;
	private readonly ISepidarDbRetryPolicy _retryPolicy;
	private readonly ILogger<SepidarDbStockRepository> _logger;

	public SepidarDbStockRepository(
		SepidarDbContext context,
		IOptions<SepidarDbOptions> options,
		ISepidarDbRetryPolicy retryPolicy,
		ILogger<SepidarDbStockRepository> logger)
	{
		_context = context;
		_options = options.Value;
		_retryPolicy = retryPolicy;
		_logger = logger;
	}

	public async Task<IReadOnlyCollection<Stock>> GetAllAsync(CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var entities = await _context.Stocks
				.OrderBy(s => s.StockId)
				.ToListAsync(token);

			return StockMapper.ToDomain(entities);
		}, "SepidarDbStockRepository.GetAll", cancellationToken);
	}

	public Task<IReadOnlyCollection<Stock>> GetAllLiveAsync(CancellationToken cancellationToken)
		=> GetAllAsync(cancellationToken);

	public async Task<PagedResult<Stock>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var query = _context.Stocks.OrderBy(s => s.StockId);

			var totalCount = await query.CountAsync(token);

			var entities = await query
				.Skip((pageNumber - 1) * pageSize)
				.Take(pageSize)
				.ToListAsync(token);

			var stocks = StockMapper.ToDomain(entities);

			return new PagedResult<Stock>(stocks, pageNumber, pageSize, totalCount);
		}, "SepidarDbStockRepository.GetPaged", cancellationToken);
	}

	public async Task<Stock?> GetByIdAsync(string id, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Stock, id);
			if (providerId is null)
			{
				return null;
			}

			var entity = await _context.Stocks
				.Where(s => s.StockId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				return null;
			}

			return StockMapper.ToDomain(entity);
		}, "SepidarDbStockRepository.GetById", cancellationToken);
	}

	public async Task<Stock> CreateAsync(Stock stock, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var entity = new Models.StockEntity
			{
				Code = 0,
				Title = stock.Title,
				IsActive = true
			};

			_context.Stocks.Add(entity);
			await _context.SaveChangesAsync(token);

			return StockMapper.ToDomain(entity);
		}, "SepidarDbStockRepository.Create", cancellationToken);
	}

	public async Task<Stock> UpdateAsync(string id, Stock stock, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Stock, id);
			if (providerId is null)
			{
				throw new NotFoundException("Stock", id);
			}

			var entity = await _context.Stocks
				.Where(s => s.StockId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				throw new NotFoundException("Stock", id);
			}

			entity.Title = stock.Title;

			await _context.SaveChangesAsync(token);

			return StockMapper.ToDomain(entity);
		}, "SepidarDbStockRepository.Update", cancellationToken);
	}

	public async Task DeleteAsync(string id, CancellationToken cancellationToken)
	{
		await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Stock, id);
			if (providerId is null)
			{
				throw new NotFoundException("Stock", id);
			}

			var entity = await _context.Stocks
				.Where(s => s.StockId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				throw new NotFoundException("Stock", id);
			}

			_context.Stocks.Remove(entity);
			await _context.SaveChangesAsync(token);
		}, "SepidarDbStockRepository.Delete", cancellationToken);
	}
}
