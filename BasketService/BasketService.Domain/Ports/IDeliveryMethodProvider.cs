using BasketService.Domain.Enums;

namespace BasketService.Domain.Ports;

public interface IDeliveryMethodProvider
{
    Task<DeliveryMethodDto> GetAsync(DeliveryMethodType type);
    Task<List<DeliveryMethodDto>> GetAllActiveAsync();
    Task<decimal> GetBaseCostAsync(DeliveryMethodType type);
}

public sealed class DeliveryMethodDto
{
    public DeliveryMethodType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public decimal BaseCost { get; set; }
    public bool IsActive { get; set; }
}
