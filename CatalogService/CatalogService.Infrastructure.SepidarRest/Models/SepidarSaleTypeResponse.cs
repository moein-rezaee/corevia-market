namespace CatalogService.Infrastructure.Sepidar.Models;

internal sealed class SepidarSaleTypeResponse
{
    public int SaleTypeID { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Market { get; set; }
    public bool IsAvailable { get; set; }
}
