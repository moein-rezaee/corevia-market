using EventBus.Core;

namespace OrderService.Application.Features.Orders.Events;

public sealed record OrderCreated : IntegrationEvent
{
	public override string SourceService => "OrderService";

	public string OrderId { get; init; } = string.Empty;
	public string? AddressId { get; init; }
	public string? CurrencyId { get; init; }
	public string? CustomerId { get; init; }
	public int ItemCount { get; init; }
	public DateTime OrderDate { get; init; }
	public int? OrderNumber { get; init; }
	public decimal TotalAmount { get; init; }
}
