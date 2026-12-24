using System.ComponentModel.DataAnnotations;

namespace BasketService.Domain.Entities;

public enum PaymentMethod
{
    [Display(Name = "Online")]
    Online = 1,

    [Display(Name = "PayInStore")]
    PayInStore = 2
}

