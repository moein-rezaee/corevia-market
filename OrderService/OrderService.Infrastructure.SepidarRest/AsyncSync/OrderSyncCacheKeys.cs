namespace OrderService.Infrastructure.SepidarRest.AsyncSync;

internal static class OrderSyncCacheKeys
{
    public static string Order(string localOrderId) => $"order:sepidar-sync:order:{localOrderId}";
    public static string ProviderOrder(string providerOrderId) => $"order:sepidar-sync:provider:{providerOrderId}:local";
    public static string CustomerOrders(string customerId) => $"order:sepidar-sync:customer:{customerId}:orders";
    public static string Request(string localOrderId) => $"order:sepidar-sync:request:{localOrderId}";
    public static string Lease(string localOrderId) => $"order:sepidar-sync:lease:{localOrderId}";
    public static string Basket(Guid basketId) => $"order:sepidar-sync:basket:{basketId}";
}
