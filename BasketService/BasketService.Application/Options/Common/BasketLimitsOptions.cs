namespace BasketService.Application.Options.Common;

public sealed class BasketLimitsOptions
{
    public int MaxItems { get; set; } = 2000;

    public decimal MaxTotalPrice { get; set; } = 10000000000;
}
