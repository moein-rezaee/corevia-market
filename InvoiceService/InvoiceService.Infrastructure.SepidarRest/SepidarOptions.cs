namespace InvoiceService.Infrastructure.Sepidar;

public sealed class SepidarOptions
{
    public string ProviderName { get; set; } = "sepidar";
    public string BaseUrl { get; set; } = string.Empty;
    public SepidarCacheOptions Cache { get; set; } = new();
}

public sealed class SepidarCacheOptions
{
    public int InvoicesMinutes { get; set; } = 5;
    public int InvoicesSnapshotMinutes { get; set; } = 10;
}

