namespace DidarSyncService.Application.Options;

public sealed class DidarApiOptions
{
    public const string SectionName = "DidarApi";

    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 60;
    public int MaxPerPage { get; set; } = 100;
    public int RateLimitPerMinute { get; set; } = 60;
    public int RetryCount { get; set; } = 3;
    public string ApiKeyQueryName { get; set; } = "apikey";
    public string ProductSearchEndpoint { get; set; } = "api/product/search";
    public string ProductSaveEndpoint { get; set; } = "api/product/save";
    public string ProductUpdateEndpoint { get; set; } = "api/product/save/{id}";
    public string ProductCategoriesEndpoint { get; set; } = "api/product/categories";
    public string DefaultProductCategoryId { get; set; } = string.Empty;
    public string DealSearchEndpoint { get; set; } = "api/deal/search";
    public string DealGetEndpoint { get; set; } = "api/deal/get/{id}";
    public string InvoiceSearchEndpoint { get; set; } = "api/invoice/search";
    public string InvoiceGetEndpoint { get; set; } = "api/invoice/get/{id}";
    public string InvoiceListByDealEndpoint { get; set; } = "api/AccountingInvoice/GetListByDealId";
    public string InvoiceSellerInfoEndpoint { get; set; } = "api/AccountingInvoice/GetSellerInfo";
    public string InvoiceBizDomainId { get; set; } = string.Empty;
    public string SearchFromField { get; set; } = "From";
    public string SearchLimitField { get; set; } = "Limit";
    public string SearchCriteriaField { get; set; } = "Criteria";
    public string OrderCursorName { get; set; } = "DidarApprovedInvoices.ChangedAfter";
    [Obsolete("Use ApprovedInvoiceStatuses. Deal/order status is not a valid readiness signal for Sepidar order sync.")]
    public string[] AllowedOrderStatuses { get; set; } = [];
    public string[] ApprovedInvoiceStatuses { get; set; } = [];
    public bool AllowAllOrderStatuses { get; set; }
}
