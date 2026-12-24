namespace CatalogService.Infrastructure.SepidarDB.Models;

/// <summary>
/// EF Core entity for SLS.SaleType table
/// </summary>
internal sealed class SaleTypeEntity
{
	public int SaleTypeId { get; set; }
	public int Number { get; set; }
	public string Title { get; set; } = string.Empty;
	public string? TitleEn { get; set; }
	public int SaleTypeMarket { get; set; }
	public int? PartSalesSLRef { get; set; }
	public int? ServiceSalesSLRef { get; set; }
	public int? PartSalesReturnSLRef { get; set; }
	public int? ServiceSalesReturnSLRef { get; set; }
	public int? PartSalesDiscountSLRef { get; set; }
	public int? ServiceSalesDiscountSLRef { get; set; }
	public int? SalesAdditionSLRef { get; set; }
	public int Version { get; set; }
}
