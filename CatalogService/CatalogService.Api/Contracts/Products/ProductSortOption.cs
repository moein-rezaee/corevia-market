using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace CatalogService.Api.Contracts.Products;

[TypeConverter(typeof(ProductSortOptionTypeConverter))]
public enum ProductSortOption
{
    [Display(Name = "عنوان")]
    Title = 1,

    [Display(Name = "کد")]
    Code = 2,

    [Display(Name = "قیمت")]
    PriceValue = 3,

    [Display(Name = "وزن")]
    Weight = 4,

    [Display(Name = "حجم")]
    Volume = 5,

    [Display(Name = "مالیات")]
    TaxRate = 6,

    [Display(Name = "حقوق گمرکی")]
    DutyRate = 7,

    [Display(Name = "موجودی")]
    Stock = 8
}
