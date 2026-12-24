namespace CatalogService.Infrastructure.Sepidar.Models;

internal sealed class SepidarStockResponse
{
    public int StockID { get; set; }
    public int Code { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
