using BusinessIdExtension.Core;
using BusinessIdExtension.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OrderService.Domain.Entities;
using OrderService.Domain.Ports;
using OrderService.Infrastructure.SepidarDB.Data;
using OrderService.Infrastructure.SepidarDB.Mappers;
using OrderService.Infrastructure.SepidarDB.Models;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace OrderService.Infrastructure.SepidarDB.Repositories;

/// <summary>
/// Read-only query repository implementation for Sepidar database
/// </summary>
internal sealed class SepidarDbOrderQueryRepository(
	    SepidarDbContext context,
	    IOptions<SepidarDbOptions> options,
	    IBusinessIdEncoder businessIdEncoder,
	    ILogger<SepidarDbOrderQueryRepository> logger) : IOrderQueryRepository
{
	private readonly SepidarDbContext _context = context;
	private readonly SepidarDbOptions _options = options.Value;
	private readonly IBusinessIdEncoder _businessIdEncoder = businessIdEncoder;
	private readonly ILogger<SepidarDbOrderQueryRepository> _logger = logger;

	public Task RefreshAsync(CancellationToken cancellationToken)
	{
		_context.ChangeTracker.Clear();
		return Task.CompletedTask;
	}

	public async Task<Order?> GetByIdAsync(string id, CancellationToken cancellationToken)
	{
		var providerId = BusinessIdGenerator.TryGetProviderId(
			_businessIdEncoder.ProviderName,
			"Order",
			id);
		if (providerId is null)
		{
			return null;
		}

		var entity = await _context.Quotations
		    .Include(q => q.Items)
		    .FirstOrDefaultAsync(q => q.QuotationId == providerId.Value, cancellationToken);

		return entity is null ? null : QuotationMapper.ToDomain(entity);
	}

	public async Task<(IReadOnlyCollection<Order> Items, int TotalCount)> GetPagedAsync(
	    string? customerId,
	    OrderStatus? status,
	    int pageNumber,
	    int pageSize,
	    CancellationToken cancellationToken)
	{
		var query = _context.Quotations.AsQueryable();

		// Filter by customer
		if (!string.IsNullOrWhiteSpace(customerId))
		{
			var customerProviderId = BusinessIdGenerator.TryGetProviderId(
			    _businessIdEncoder.ProviderName,
			    "Customer",
			    customerId);

			if (customerProviderId.HasValue)
			{
				query = query.Where(q => q.CustomerPartyRef == customerProviderId.Value);
			}
		}

		// Filter by status
		if (status.HasValue)
		{
			query = ApplyStatusFilter(query, status.Value);
		}

		var totalCount = await query.CountAsync(cancellationToken);

		var entities = await query
		    .AsNoTracking()
		    .OrderByDescending(q => q.Date)
		    .ThenByDescending(q => q.Number)
		    .Skip((pageNumber - 1) * pageSize)
		    .Take(pageSize)
		    .Include(q => q.Items)
		    .ToListAsync(cancellationToken);

		var items = QuotationMapper.ToDomain(entities);

		return (items, totalCount);
	}

	private static IQueryable<QuotationEntity> ApplyStatusFilter(
	    IQueryable<QuotationEntity> query,
	    OrderStatus status)
	{
		// Map domain OrderStatus to Closed flag
		return status switch
		{
			OrderStatus.Draft => query.Where(q => !q.Closed),
			OrderStatus.Confirmed => query.Where(q => q.Closed),
			OrderStatus.Cancelled => query.Where(q => q.Closed),
			_ => query
		};
	}
}
