using BusinessIdExtension.Core;
using ErrorHandling.Core.Exceptions;
using InvoiceService.Domain.Clients;
using InvoiceService.Domain.Ports;
using Microsoft.Extensions.Configuration;
using ProviderPolicyExtension.Core;
using ProviderPolicyExtension.Core.EntityNames;

namespace InvoiceService.Infrastructure.SepidarRest.Mappers;

public sealed class OrderToInvoiceMapper : IOrderToInvoiceMapper
{
    private readonly string _providerName;

    public OrderToInvoiceMapper(IConfiguration configuration)
    {
        _providerName = configuration["SEPIDAR_PROVIDER_NAME"] ?? ProviderNames.Sepidar;
    }

    public SepidarInvoiceRequestDto MapOrderToSepidarInvoice(OrderDto order)
    {
        return new SepidarInvoiceRequestDto
        {
            GUID = Guid.NewGuid().ToString(),
            CustomerRef = ResolveProviderRef(order.CustomerId, SepidarEntityNames.Customer),
            CurrencyRef = ResolveProviderRef(order.CurrencyId, SepidarEntityNames.Currency),
            SaleTypeRef = ResolveProviderRef(order.SaleTypeId, SepidarEntityNames.SaleType),
            AddressRef = ResolveProviderRef(order.AddressId, SepidarEntityNames.Address),
            DiscountOnCustomer = order.Discount,
            Price = order.Price,
            Discount = order.Discount,
            Tax = order.Tax ?? 0,
            Duty = order.Duty ?? 0,
            Addition = order.Addition ?? 0,
            Items = order.Items.Select(item => new SepidarInvoiceItemDto
            {
                ItemRef = ResolveProviderRef(item.ItemId, SepidarEntityNames.Item),
                Quantity = item.Quantity,
                UnitPrice = item.Price,
                Discount = item.Discount
            }).ToArray()
        };
    }

    private int ResolveProviderRef(string businessId, string entityName)
    {
        if (!Guid.TryParse(businessId, out var guid))
        {
            throw new BadRequestException($"Invalid business ID format for {entityName}: {businessId}");
        }

        var providerId = BusinessIdGenerator.TryGetProviderId(_providerName, entityName, guid);
        if (!providerId.HasValue)
        {
            throw new BadRequestException($"Cannot resolve provider ID for {entityName}: {businessId}");
        }

        return providerId.Value;
    }
}
