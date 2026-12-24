namespace OrderService.Infrastructure.Sepidar.Options;

public sealed class SepidarOptions
{
    public string ProviderName { get; set; } = "sepidar";
    public string BaseUrl { get; set; } = string.Empty;
    public SepidarCacheOptions Cache { get; set; } = new();
}

