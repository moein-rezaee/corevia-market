namespace BasketService.Application.Options.Common;

public sealed class BasketExpirationOptions
{
    /// <summary>
    /// Number of days before guest basket expires. Default: 7 days
    /// </summary>
    public int GuestBasketDaysValid { get; set; } = 7;
}
