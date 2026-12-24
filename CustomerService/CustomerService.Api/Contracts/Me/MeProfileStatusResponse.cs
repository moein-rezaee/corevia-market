using CustomerService.Domain.Entities;

namespace CustomerService.Api.Contracts.Me;

public sealed record MeProfileStatusResponse(
    bool PhoneVerified,
    bool HasCustomer,
    bool IsProfileComplete,
    string RequiredAction,
    CustomerType? CustomerType,
    bool IsCustomerTypeEditable);
