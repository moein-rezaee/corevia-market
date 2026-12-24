namespace InvoiceService.Infrastructure.SepidarDB;

public sealed class SepidarDbOptions
{
	public string ConnectionString { get; set; } = string.Empty;
	public string ProviderName { get; set; } = "sepidar";
	public int CommandTimeoutSeconds { get; set; } = 30;
	public SepidarDbWriteOptions Write { get; set; } = new();
}

public sealed class SepidarDbWriteOptions
{
	public int AppLockTimeoutSeconds { get; set; } = 15;
}
