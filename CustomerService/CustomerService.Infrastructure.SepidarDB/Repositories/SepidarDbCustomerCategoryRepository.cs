using BusinessIdExtension.Core;
using CustomerService.Domain.Common;
using CustomerService.Domain.Entities;
using CustomerService.Domain.Ports;
using CustomerService.Infrastructure.SepidarDB.Data;
using CustomerService.Infrastructure.SepidarDB.Mappers;
using CustomerService.Infrastructure.SepidarDB.Models;
using ErrorHandling.Core.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;
using System.Globalization;

namespace CustomerService.Infrastructure.SepidarDB.Repositories;

internal sealed class SepidarDbCustomerCategoryRepository : ICustomerCategoryRepository
{
    private readonly SepidarDbContext _context;
    private readonly SepidarDbOptions _options;
    private readonly ILogger<SepidarDbCustomerCategoryRepository> _logger;

    public SepidarDbCustomerCategoryRepository(
        SepidarDbContext context,
        IOptions<SepidarDbOptions> options,
        ILogger<SepidarDbCustomerCategoryRepository> logger)
    {
        _context = context;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<CustomerCategory?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        var businessId = id.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Category, businessId);
        if (providerId is null)
        {
            return null;
        }

        var entity = await _context.Groupings
            .Where(g => g.GroupingId == providerId.Value && g.EntityType != null && g.EntityType.Contains("Party"))
            .FirstOrDefaultAsync(cancellationToken);

        return entity is null ? null : GroupingMapper.ToDomain(entity);
    }

    public async Task<IReadOnlyCollection<CustomerCategory>> GetAllAsync(CancellationToken cancellationToken)
    {
        var entities = await _context.Groupings
            .Where(g => g.EntityType != null && g.EntityType.Contains("Party"))
            .ToListAsync(cancellationToken);

        return GroupingMapper.ToDomain(entities);
    }

    public async Task<PagedResult<CustomerCategory>> GetPagedAsync(int pageNumber, int pageSize, CancellationToken cancellationToken)
    {
        var query = _context.Groupings
            .Where(g => g.EntityType != null && g.EntityType.Contains("Party"))
            .OrderBy(g => g.GroupingId);

        var totalCount = await query.CountAsync(cancellationToken);

        var entities = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var categories = GroupingMapper.ToDomain(entities);

        return new PagedResult<CustomerCategory>(categories, totalCount, pageNumber, pageSize);
    }

    public async Task<CustomerCategory> CreateAsync(CustomerCategory category, CancellationToken cancellationToken)
    {
        var entity = new GroupingEntity
        {
            Title = category.Title,
            Code = category.Code.ToString(CultureInfo.InvariantCulture),
            EntityType = "Party"
        };

        _context.Groupings.Add(entity);
        await _context.SaveChangesAsync(cancellationToken);

        return GroupingMapper.ToDomain(entity);
    }

    public async Task<CustomerCategory> UpdateAsync(Guid id, CustomerCategory category, CancellationToken cancellationToken)
    {
        var businessId = id.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Category, businessId);
        if (providerId is null)
        {
            throw new NotFoundException("CustomerCategory", businessId);
        }

        var entity = await _context.Groupings
            .Where(g => g.GroupingId == providerId.Value && g.EntityType != null && g.EntityType.Contains("Party"))
            .FirstOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            throw new NotFoundException("CustomerCategory", businessId);
        }

        entity.Title = category.Title;
        entity.Code = category.Code.ToString(CultureInfo.InvariantCulture);

        await _context.SaveChangesAsync(cancellationToken);

        return GroupingMapper.ToDomain(entity);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var businessId = id.ToString();
        var providerId = BusinessIdGenerator.TryGetProviderId(ProviderNames.Sepidar, SepidarEntityNames.Category, businessId);
        if (providerId is null)
        {
            throw new NotFoundException("CustomerCategory", businessId);
        }

        var entity = await _context.Groupings
            .Where(g => g.GroupingId == providerId.Value && g.EntityType != null && g.EntityType.Contains("Party"))
            .FirstOrDefaultAsync(cancellationToken);

        if (entity is null)
        {
            throw new NotFoundException("CustomerCategory", businessId);
        }

        _context.Groupings.Remove(entity);
        await _context.SaveChangesAsync(cancellationToken);
    }
}
