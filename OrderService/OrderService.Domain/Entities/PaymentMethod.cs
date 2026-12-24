using System.ComponentModel.DataAnnotations;

namespace OrderService.Domain.Entities;

/// <summary>
/// روش پرداخت
/// </summary>
public enum PaymentMethod
{
    [Display(Name = "OnlinePayment")]
    OnlinePayment = 1,

    [Display(Name = "PayInStore")]
    PayInStore = 2
}
