using System.ComponentModel.DataAnnotations;

namespace CatalogService.Domain.Entities;

public enum ItemSortField
{
    [Display(Name = "عنوان")]
    Title = 1,

    [Display(Name = "کد")]
    Code = 2,

    [Display(Name = "بارکد")]
    Barcode = 3
}
