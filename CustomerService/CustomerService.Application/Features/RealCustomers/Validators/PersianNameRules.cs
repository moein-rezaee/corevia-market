namespace CustomerService.Application.Features.RealCustomers.Validators;

internal static class PersianNameRules
{
    public const string Pattern = @"^[آ-ی ء‌]+$";
    public const string Message = "Name must contain Persian letters and spaces only.";
}
