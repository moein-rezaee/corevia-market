namespace CustomerService.Infrastructure.Cache;

internal static class CacheKeys
{
    private const string Prefix = "customer-service";

    public static string Customers => $"{Prefix}:customers";
    public static string CustomersSnapshot => $"{Customers}:snapshot";
    public static string Categories => $"{Prefix}:categories";
    public static string CategoriesSnapshot => $"{Categories}:snapshot";
    public static string AdministrativeDivisions => $"{Prefix}:administrative-divisions";
    public static string AdministrativeDivisionsSnapshot => $"{AdministrativeDivisions}:snapshot";
}
