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

internal sealed class SepidarDbSaleTypeRepository : ISaleTypeRepository
{
	private readonly SepidarDbContext _context;
	private readonly SepidarDbOptions _options;
	private readonly ISepidarDbRetryPolicy _retryPolicy;
	private readonly ILogger<SepidarDbSaleTypeRepository> _logger;

	public SepidarDbSaleTypeRepository(
		SepidarDbContext context,
		IOptions<SepidarDbOptions> options,
		ISepidarDbRetryPolicy retryPolicy,
		ILogger<SepidarDbSaleTypeRepository> logger)
	{
		_context = context;
		_options = options.Value;
		_retryPolicy = retryPolicy;
		_logger = logger;
	}

	public async Task<IReadOnlyCollection<SaleType>> GetAllAsync(CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var entities = await _context.SaleTypes
				.OrderBy(s => s.SaleTypeId)
				.ToListAsync(token);

			return SaleTypeMapper.ToDomain(entities);
		}, "SepidarDbSaleTypeRepository.GetAll", cancellationToken);
	}

	public async Task<PagedResult<SaleType>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var query = _context.SaleTypes.OrderBy(s => s.SaleTypeId);

			var totalCount = await query.CountAsync(token);

			var entities = await query
				.Skip((pageNumber - 1) * pageSize)
				.Take(pageSize)
				.ToListAsync(token);

			var saleTypes = SaleTypeMapper.ToDomain(entities);

			return new PagedResult<SaleType>(saleTypes, pageNumber, pageSize, totalCount);
		}, "SepidarDbSaleTypeRepository.GetPaged", cancellationToken);
	}

	public async Task<SaleType?> GetByIdAsync(string id, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.SaleType, id);
			if (providerId is null)
			{
				return null;
			}

			var entity = await _context.SaleTypes
				.Where(s => s.SaleTypeId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				return null;
			}

			return SaleTypeMapper.ToDomain(entity);
		}, "SepidarDbSaleTypeRepository.GetById", cancellationToken);
	}

	public async Task<SaleType> CreateAsync(SaleType saleType, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var entity = new Models.SaleTypeEntity
			{
				Title = saleType.Title
			};

			_context.SaleTypes.Add(entity);
			await _context.SaveChangesAsync(token);

			return SaleTypeMapper.ToDomain(entity);
		}, "SepidarDbSaleTypeRepository.Create", cancellationToken);
	}

	public async Task<SaleType> UpdateAsync(string id, SaleType saleType, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.SaleType, id);
			if (providerId is null)
			{
				throw new NotFoundException("SaleType", id);
			}

			var entity = await _context.SaleTypes
				.Where(s => s.SaleTypeId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				throw new NotFoundException("SaleType", id);
			}

			entity.Title = saleType.Title;

			await _context.SaveChangesAsync(token);

			return SaleTypeMapper.ToDomain(entity);
		}, "SepidarDbSaleTypeRepository.Update", cancellationToken);
	}

	public async Task DeleteAsync(string id, CancellationToken cancellationToken)
	{
		await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.SaleType, id);
			if (providerId is null)
			{
				throw new NotFoundException("SaleType", id);
			}

			var entity = await _context.SaleTypes
				.Where(s => s.SaleTypeId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				throw new NotFoundException("SaleType", id);
			}

			_context.SaleTypes.Remove(entity);
			await _context.SaveChangesAsync(token);
		}, "SepidarDbSaleTypeRepository.Delete", cancellationToken);
	}
}
