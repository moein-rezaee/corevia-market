namespace CustomerService.Application.Features.Customers.Queries.Common;

using CustomerService.Application.Features.LegalCustomers.Queries.GetPaged;
using CustomerService.Application.Features.RealCustomers.Queries.GetPaged;

public static class SortFieldMapper
{
    public static CustomerSortField ToCustomerSortField(this RealCustomerSortField sort)
        => sort switch
        {
            RealCustomerSortField.FirstName => CustomerSortField.FirstName,
            RealCustomerSortField.LastName => CustomerSortField.LastName,
            RealCustomerSortField.Code => CustomerSortField.Code,
            RealCustomerSortField.NationalId => CustomerSortField.NationalId,
            RealCustomerSortField.Title => CustomerSortField.Title,
            _ => CustomerSortField.FirstName
        };

    public static CustomerSortField ToCustomerSortField(this LegalCustomerSortField sort)
        => sort switch
        {
            LegalCustomerSortField.CompanyName => CustomerSortField.CompanyName,
            LegalCustomerSortField.Title => CustomerSortField.Title,
            LegalCustomerSortField.Code => CustomerSortField.Code,
            LegalCustomerSortField.EconomicCode => CustomerSortField.EconomicCode,
            _ => CustomerSortField.CompanyName
        };
}
