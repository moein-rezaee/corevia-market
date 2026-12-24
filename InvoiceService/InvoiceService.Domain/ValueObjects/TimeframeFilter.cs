using System.ComponentModel.DataAnnotations;

namespace InvoiceService.Domain.ValueObjects;

public enum TimeframeFilter
{
    [Display(Name = "One Month")]
    OneMonth = 1,

    [Display(Name = "Three Months")]
    ThreeMonths = 3,

    [Display(Name = "Six Months")]
    SixMonths = 6
}
