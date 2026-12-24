namespace CustomerService.Infrastructure.Sepidar;

public sealed class SepidarOptions
{
    public string ProviderName { get; set; } = "sepidar";
    public string BaseUrl { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 30;
    public SepidarCacheTtlOptions CacheTtl { get; set; } = new();

    // Administrative division type codes from upstream (configurable)
    public SepidarDivisionTypeOptions DivisionTypes { get; set; } = new();
}

public sealed class SepidarCacheTtlOptions
{
    public int CustomersMinutes { get; set; } = 1;
    public int CustomersSnapshotMinutes { get; set; } = 30;
    public int CategoriesMinutes { get; set; } = 1;
    public int CategoriesSnapshotMinutes { get; set; } = 30;
    public int AdministrativeDivisionsMinutes { get; set; } = 720;
    public int AdministrativeDivisionsSnapshotMinutes { get; set; } = 1440;
}

public sealed class SepidarDivisionTypeOptions
{
    public int Country { get; set; } = 1;
    public int Province { get; set; } = 2;
    public int City { get; set; } = 3;
}
