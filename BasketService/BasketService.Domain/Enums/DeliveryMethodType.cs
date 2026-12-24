using System.ComponentModel.DataAnnotations;

namespace BasketService.Domain.Enums;

public enum DeliveryMethodType
{
    [Display(Name = "تحویل در فروشگاه")]
    PayInStore = 1,

    [Display(Name = "پس‌کرایه با دکاپست")]
    CodPost = 2
}
