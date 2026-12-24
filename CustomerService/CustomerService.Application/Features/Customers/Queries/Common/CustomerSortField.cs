using System.ComponentModel.DataAnnotations;

namespace CustomerService.Application.Features.Customers.Queries.Common;

public enum CustomerSortField
{
    [Display(Name = "نام")]
    FirstName = 1,
    [Display(Name = "نام خانوادگی")]
    LastName = 2,
    [Display(Name = "نام شرکت")]
    CompanyName = 3,
    [Display(Name = "کد مشتری")]
    Code = 4,
    [Display(Name = "کد ملی")]
    NationalId = 5,
    [Display(Name = "کد اقتصادی")]
    EconomicCode = 6,
    [Display(Name = "عنوان")]
    Title = 7
}
