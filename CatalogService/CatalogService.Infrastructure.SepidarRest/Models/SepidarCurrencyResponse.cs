namespace CatalogService.Infrastructure.Sepidar.Models;

internal sealed class SepidarCurrencyResponse
{
    public int CurrencyID { get; set; }
    public string Title { get; set; } = string.Empty;
    public bool IsMain { get; set; }
    public int PrecisionCount { get; set; }
}
