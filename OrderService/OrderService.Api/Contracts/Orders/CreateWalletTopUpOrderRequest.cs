using OrderService.Application.Features.Orders.Commands.CreateWalletTopUp;

namespace OrderService.Api.Contracts.Orders;

public sealed class CreateWalletTopUpOrderRequest
{
    public Guid TopUpIntentId { get; init; }

    public string UserId { get; init; } = string.Empty;

    public string? PhoneNumber { get; init; }

    public decimal Amount { get; init; }

    public CreateWalletTopUpOrderCommand ToCommand()
        => new(TopUpIntentId, UserId, PhoneNumber, Amount);
}
