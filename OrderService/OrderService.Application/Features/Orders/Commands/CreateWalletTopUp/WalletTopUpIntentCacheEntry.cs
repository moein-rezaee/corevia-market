using OrderService.Application.Features.Orders.Dtos;

namespace OrderService.Application.Features.Orders.Commands.CreateWalletTopUp;

public sealed record WalletTopUpIntentCacheEntry(
    Guid TopUpIntentId,
    string UserId,
    decimal Amount,
    string Status,
    DateTimeOffset CreatedAt,
    OrderDto? Order)
{
    public const string PendingStatus = "pending";
    public const string CompletedStatus = "completed";

    public bool IsCompleted => string.Equals(Status, CompletedStatus, StringComparison.OrdinalIgnoreCase) && Order is not null;
}
