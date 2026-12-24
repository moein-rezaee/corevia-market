using System.ComponentModel.DataAnnotations;

namespace OrderService.Domain.Entities;

/// <summary>
/// روش تحویل محصول
/// </summary>
public enum DeliveryMethod
{
    [Display(Name = "PayInStore")]
    PayInStore = 1,

    [Display(Name = "CodPost")]
    CodPost = 2
}
