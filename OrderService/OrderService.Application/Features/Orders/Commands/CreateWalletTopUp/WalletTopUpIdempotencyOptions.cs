namespace OrderService.Application.Features.Orders.Commands.CreateWalletTopUp;

public sealed class WalletTopUpIdempotencyOptions
{
    public int IdempotencyTtlMinutes { get; set; } = 1440;
    public int PendingWaitMilliseconds { get; set; } = 5000;
    public int PendingPollMilliseconds { get; set; } = 250;

    public TimeSpan Ttl => TimeSpan.FromMinutes(IdempotencyTtlMinutes > 0 ? IdempotencyTtlMinutes : 1440);
    public TimeSpan PendingWait => TimeSpan.FromMilliseconds(PendingWaitMilliseconds > 0 ? PendingWaitMilliseconds : 5000);
    public TimeSpan PendingPoll => TimeSpan.FromMilliseconds(PendingPollMilliseconds > 0 ? PendingPollMilliseconds : 250);
}
