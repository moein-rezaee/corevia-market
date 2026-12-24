using System.ComponentModel.DataAnnotations;

namespace OrderService.Domain.Entities;

public enum OrderStatus
{
    [Display(Name = "Draft")]
    Draft = 1,

    [Display(Name = "Pending")]
    Pending = 2,

    [Display(Name = "Confirmed")]
    Confirmed = 3,

    [Display(Name = "PaymentFailed")]
    PaymentFailed = 4,

    [Display(Name = "Cancelled")]
    Cancelled = 5
}

