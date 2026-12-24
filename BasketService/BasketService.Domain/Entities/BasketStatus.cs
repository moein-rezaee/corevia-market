using System.ComponentModel.DataAnnotations;

namespace BasketService.Domain.Entities;

public enum BasketStatus
{
    [Display(Name = "Active")]
    Active = 1,

    [Display(Name = "Locked")]
    Locked = 2,

    [Display(Name = "CheckedOut")]
    CheckedOut = 3,

    [Display(Name = "Expired")]
    Expired = 4,

    [Display(Name = "Cancelled")]
    Cancelled = 5
}

