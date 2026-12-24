using BasketService.Application.Options.Common;
using BasketService.Domain.Enums;
using BasketService.Domain.Ports;
using ErrorHandling.Core.Exceptions;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;

namespace BasketService.Infrastructure.Providers;

public sealed class LocalDeliveryMethodProvider : IDeliveryMethodProvider
{
    private readonly DeliveryMethodsOptions _options;

    public LocalDeliveryMethodProvider(IOptions<DeliveryMethodsOptions> options)
    {
        _options = options.Value;
    }

    public Task<DeliveryMethodDto> GetAsync(DeliveryMethodType type)
    {
        var key = type.ToString();
        if (!_options.Methods.TryGetValue(key, out var metadata))
        {
            throw new NotFoundException($"DeliveryMethod '{type}' not found in configuration");
        }

        var displayAttribute = type.GetType()
            .GetField(type.ToString())
            ?.GetCustomAttributes(typeof(DisplayAttribute), false)
            .FirstOrDefault() as DisplayAttribute;

        var dto = new DeliveryMethodDto
        {
            Type = type,
            Title = displayAttribute?.Name ?? key,
            Description = metadata.Description,
            BaseCost = metadata.BaseCost,
            IsActive = metadata.IsActive
        };

        return Task.FromResult(dto);
    }

    public async Task<List<DeliveryMethodDto>> GetAllActiveAsync()
    {
        var allTypes = Enum.GetValues<DeliveryMethodType>();
        var results = new List<DeliveryMethodDto>();

        foreach (var type in allTypes)
        {
            var dto = await GetAsync(type);
            if (dto.IsActive)
            {
                results.Add(dto);
            }
        }

        return results;
    }

    public async Task<decimal> GetBaseCostAsync(DeliveryMethodType type)
    {
        var dto = await GetAsync(type);
        return dto.BaseCost;
    }
}
