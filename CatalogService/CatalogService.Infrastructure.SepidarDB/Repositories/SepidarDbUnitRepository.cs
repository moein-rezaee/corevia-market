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

internal sealed class SepidarDbUnitRepository : IUnitRepository
{
	private readonly SepidarDbContext _context;
	private readonly SepidarDbOptions _options;
	private readonly ISepidarDbRetryPolicy _retryPolicy;
	private readonly ILogger<SepidarDbUnitRepository> _logger;

	public SepidarDbUnitRepository(
		SepidarDbContext context,
		IOptions<SepidarDbOptions> options,
		ISepidarDbRetryPolicy retryPolicy,
		ILogger<SepidarDbUnitRepository> logger)
	{
		_context = context;
		_options = options.Value;
		_retryPolicy = retryPolicy;
		_logger = logger;
	}

	public async Task<IReadOnlyCollection<Unit>> GetAllAsync(CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var entities = await _context.Units
				.OrderBy(u => u.UnitId)
				.ToListAsync(token);

			return UnitMapper.ToDomain(entities);
		}, "SepidarDbUnitRepository.GetAll", cancellationToken);
	}

	public async Task<PagedResult<Unit>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var query = _context.Units.OrderBy(u => u.UnitId);

			var totalCount = await query.CountAsync(token);

			var entities = await query
				.Skip((pageNumber - 1) * pageSize)
				.Take(pageSize)
				.ToListAsync(token);

			var units = UnitMapper.ToDomain(entities);

			return new PagedResult<Unit>(units, pageNumber, pageSize, totalCount);
		}, "SepidarDbUnitRepository.GetPaged", cancellationToken);
	}

	public async Task<Unit?> GetByIdAsync(string id, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Unit, id);
			if (providerId is null)
			{
				return null;
			}

			var entity = await _context.Units
				.Where(u => u.UnitId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				return null;
			}

			return UnitMapper.ToDomain(entity);
		}, "SepidarDbUnitRepository.GetById", cancellationToken);
	}

	public async Task<Unit> CreateAsync(Unit unit, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var entity = new Models.UnitEntity
			{
				Title = unit.Title
			};

			_context.Units.Add(entity);
			await _context.SaveChangesAsync(token);

			return UnitMapper.ToDomain(entity);
		}, "SepidarDbUnitRepository.Create", cancellationToken);
	}

	public async Task<Unit> UpdateAsync(string id, Unit unit, CancellationToken cancellationToken)
	{
		return await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Unit, id);
			if (providerId is null)
			{
				throw new NotFoundException("Unit", id);
			}

			var entity = await _context.Units
				.Where(u => u.UnitId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				throw new NotFoundException("Unit", id);
			}

			entity.Title = unit.Title;

			await _context.SaveChangesAsync(token);

			return UnitMapper.ToDomain(entity);
		}, "SepidarDbUnitRepository.Update", cancellationToken);
	}

	public async Task DeleteAsync(string id, CancellationToken cancellationToken)
	{
		await _retryPolicy.ExecuteAsync(async token =>
		{
			var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Unit, id);
			if (providerId is null)
			{
				throw new NotFoundException("Unit", id);
			}

			var entity = await _context.Units
				.Where(u => u.UnitId == providerId.Value)
				.FirstOrDefaultAsync(token);

			if (entity is null)
			{
				throw new NotFoundException("Unit", id);
			}

			_context.Units.Remove(entity);
			await _context.SaveChangesAsync(token);
		}, "SepidarDbUnitRepository.Delete", cancellationToken);
	}
}
