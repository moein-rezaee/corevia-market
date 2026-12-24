namespace OrderService.Infrastructure.Sepidar.Options;

public sealed class SepidarCacheOptions
{
    public int OrdersMinutes { get; set; } = 5;
    public int OrdersSnapshotMinutes { get; set; } = 10;
}
