using System.ComponentModel.DataAnnotations;

namespace CatalogService.Domain.Entities;

public enum ItemType
{
    [Display(Name = "کالا")]
    Goods = 1,

    [Display(Name = "خدمات")]
    Service = 2,

    [Display(Name = "دارایی")]
    Asset = 3
}
