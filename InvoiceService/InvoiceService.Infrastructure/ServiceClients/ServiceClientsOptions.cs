namespace InvoiceService.Infrastructure.ServiceClients;

public sealed class ServiceClientsOptions
{
	public const string SectionName = "ServiceClients";

	public string OrderServiceBaseUrl { get; set; } = "http://order-service:5271";
	public string SepidarGatewayBaseUrl { get; set; } = "http://sepidar-gateway:5090";
	public string CatalogServiceBaseUrl { get; set; } = "http://localhost:5270";
	public string PosStartPaymentPath { get; set; } = "/v1/api/pos/purchase/callback";
	public int TimeoutSeconds { get; set; } = 180;
}
