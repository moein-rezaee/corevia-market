using System.ComponentModel.DataAnnotations;

namespace CatalogService.Application.Common.Sorting;

public enum SortDirection
{
    [Display(Name = "صعودی")]
    Asc = 1,

    [Display(Name = "نزولی")]
    Desc = 2
}
