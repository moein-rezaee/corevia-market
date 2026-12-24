namespace DidarSyncService.Application.Options;

public sealed class DidarSyncOptions
{
    public const string SectionName = "DidarSync";

    public string ProductSourceProvider { get; set; } = "Sepidar";
    public string ProductDestinationProvider { get; set; } = "Didar";
    public string OrderSourceProvider { get; set; } = "Didar";
    public string OrderDestinationProvider { get; set; } = "Sepidar";
    public DidarSyncJobOptions Jobs { get; set; } = new();
    public DidarProductSyncOptions ProductSync { get; set; } = new();
    public DidarOrderSyncOptions OrderSync { get; set; } = new();
    public DidarOrderDispatchOptions OrderDispatch { get; set; } = new();
    public DidarOutboxOptions Outbox { get; set; } = new();
    public DidarStartupOptions Startup { get; set; } = new();
    public DidarRuntimeCleanupOptions Cleanup { get; set; } = new();
}

public sealed class DidarStartupOptions
{
    public int RetryDelaySeconds { get; set; } = 10;
}

public sealed class DidarSyncJobOptions
{
    public bool EnableInitialProductSyncOnStartup { get; set; }
    public bool EnableProductSnapshotSchedule { get; set; }
    public string ProductSnapshotRunAtLocalTime { get; set; } = "14:00";
    public string ProductSnapshotScheduleTimeZoneId { get; set; } = "Asia/Tehran";
    public bool EnableOrderSyncJob { get; set; }
    public int OrderSyncIntervalSeconds { get; set; } = 300;
}

public sealed class DidarProductSyncOptions
{
    public int MaxProductsPerRun { get; set; } = 100;
    public int MaxDestinationBulkSize { get; set; } = 20;
    public int RetryCount { get; set; } = 3;
    public bool RequirePositiveStock { get; set; } = true;
    public bool RequirePositivePrice { get; set; } = true;
}

public sealed class DidarOrderSyncOptions
{
    public int MaxOrdersPerRun { get; set; } = 100;
    public int RetryCount { get; set; } = 3;
    public bool RequireActiveProductSnapshot { get; set; }
    public bool StoreRequestPayload { get; set; } = true;
    public bool StoreStackTraces { get; set; } = true;
}

public sealed class DidarOrderDispatchOptions
{
    public bool Enabled { get; set; } = true;
    public string OrderServiceEndpoint { get; set; } = "v1/api/Order";
    public int TimeoutSeconds { get; set; } = 60;
    public string? DefaultCurrencyId { get; set; } = "1";
    public string? DefaultSaleTypeId { get; set; } = "1";
    public string? DefaultStockId { get; set; } = "1";
}

public sealed class DidarOutboxOptions
{
    public bool Enabled { get; set; } = true;
    public int PollIntervalSeconds { get; set; } = 15;
    public int MaxItemsPerCycle { get; set; } = 20;
    public int LockSeconds { get; set; } = 60;
    public int BaseDelaySeconds { get; set; } = 30;
    public int MaxDelayMinutes { get; set; } = 60;
}

public sealed class DidarRuntimeCleanupOptions
{
    public bool Enabled { get; set; } = true;
    public bool RunOnStartup { get; set; }
    public int IntervalHours { get; set; } = 24;
    public int BatchSize { get; set; } = 500;
    public int BatchDelayMilliseconds { get; set; } = 100;
    public int ProductSnapshotRetentionDays { get; set; } = 1;
    public int ProductHistoryRetentionDays { get; set; } = 1;
    public int OrderHistoryRetentionDays { get; set; } = 1;
    public int WebhookHistoryRetentionDays { get; set; } = 1;
    public int OutboxRetentionDays { get; set; } = 1;
}
