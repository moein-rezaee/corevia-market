using System.ComponentModel.DataAnnotations;

namespace CatalogService.Domain.Entities;

public enum SaleTypeMarket
{
    [Display(Name = "فروش داخلی")]
    Domestic = 1,

    [Display(Name = "فروش صادراتی")]
    Export = 2
}
