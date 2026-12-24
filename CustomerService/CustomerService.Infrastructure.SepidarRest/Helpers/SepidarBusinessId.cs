using BusinessIdExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace CustomerService.Infrastructure.Sepidar.Helpers;

internal static class SepidarBusinessId
{
    private const string ProviderName = "sepidar";

    public static string Customer(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Customer, id);
    public static string Category(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Category, id);
    public static string Country(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Country, id);
    public static string Province(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Province, id);
    public static string City(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.City, id);
    public static string Address(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Address, id);
    public static string Phone(int id) => BusinessIdGenerator.ToBusinessId(ProviderName, SepidarEntityNames.Phone, id);
}
