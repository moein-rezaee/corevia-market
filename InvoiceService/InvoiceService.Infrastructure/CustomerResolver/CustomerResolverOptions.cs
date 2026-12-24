namespace InvoiceService.Infrastructure.CustomerResolver;

public sealed class CustomerResolverOptions
{
    public const string SectionName = "CustomerService";
    
    /// <summary>
    /// Base URL of CustomerService (e.g., http://customer-service:5265)
    /// </summary>
    public string BaseUrl { get; set; } = string.Empty;
    
    /// <summary>
    /// Timeout in seconds for HTTP requests
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;
}
