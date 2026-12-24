using OrderService.Application.Features.Orders.Commands.Create;
using OrderService.Domain.Entities;
using System.Text.Json.Serialization;

namespace OrderService.Api.Contracts.Orders;

public sealed class CreateOrderRequest
{
    public Guid? BasketId { get; init; }
    public string? CustomerId { get; init; }
    public string? CustomerPhone { get; init; }
    public string? CustomerEmail { get; init; }
    public string? CustomerFirstName { get; init; }
    public string? CustomerLastName { get; init; }
    public string? CustomerNationalId { get; init; }
    public string? CustomerCode { get; init; }

    /// <summary>
    /// Ordered field-name tokens (see OrderService.Domain.Ports.CustomerLookupFieldTokens)
    /// the source wants customer resolution to try, most-reliable first
    /// (roadmap Feature 3). Null/empty preserves the legacy email-then-phone
    /// behavior for callers that don't send a policy yet.
    /// </summary>
    public IReadOnlyList<string>? CustomerLookupFields { get; init; }

    /// <summary>
    /// Final, already-rendered pre-invoice description (roadmap Feature 4).
    /// The source (e.g. sync) renders its customer's template before
    /// sending this - OrderService stores it verbatim and applies no
    /// discount/gateway logic of its own. Null/empty preserves whatever
    /// this order-creation path already does by default.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Backward-compatible alias for older sync clients that sent the final
    /// pre-invoice description as "notes". New clients must use Description.
    /// When both fields are present, Description is authoritative.
    /// </summary>
    [JsonPropertyName("notes")]
    public string? Notes { get; init; }

    public string? BillingAddress { get; init; }
    public string? BillingCity { get; init; }
    public string? BillingState { get; init; }
    public string? BillingPostcode { get; init; }
    public string? StockId { get; init; }
    public string? CurrencyId { get; init; }
    public string? SaleTypeId { get; init; }
    public string? AddressId { get; init; }
    public DeliveryMethod? DeliveryMethod { get; init; }
    public PaymentMethod? PaymentMethod { get; init; }
    public decimal TotalAmount { get; init; }
    public IReadOnlyCollection<CreateOrderItemRequest> Items { get; init; } = Array.Empty<CreateOrderItemRequest>();

    public CreateOrderCommand ToCommand(string userId, string? phoneNumber)
        => new(
            userId,
            phoneNumber,
            BasketId,
            CustomerId,
            CustomerPhone,
            CustomerEmail,
            CustomerFirstName,
            CustomerLastName,
            CustomerNationalId,
            CustomerCode,
            CustomerLookupFields,
            string.IsNullOrWhiteSpace(Description) ? Notes : Description,
            BillingAddress,
            BillingCity,
            BillingState,
            BillingPostcode,
            StockId,
            CurrencyId,
            SaleTypeId,
            AddressId,
            DeliveryMethod,
            PaymentMethod,
            TotalAmount,
            Items.Select(i => new CreateOrderItemCommand(
                i.ItemId,
                i.TracingId,
                i.StockId,
                i.SaleTypeId,
                i.UnitId,
                i.Quantity,
                i.SecondaryQuantity,
                i.Fee,
                i.Price,
                i.Discount,
                i.Tax,
                i.Duty,
                i.Addition,
                i.NetPrice,
                i.ProductCode)).ToArray());
}

public sealed class CreateOrderItemRequest
{
    public string ItemId { get; init; } = string.Empty;
    /// <summary>
    /// Optional upstream product code/SKU. When supplied, Catalog verification
    /// is strict and order creation fails before persistence if it cannot be
    /// mapped to an active Sepidar item.
    /// </summary>
    public string? ProductCode { get; init; }
    public string? TracingId { get; init; }
    public string? StockId { get; init; }

    /// <summary>
    /// شناسه نوع فروش (نقدی، چکی 3 ماهه، چکی 6 ماهه و ...)
    /// </summary>
    public string? SaleTypeId { get; init; }

    /// <summary>
    /// شناسه واحد اندازه‌گیری (کیلوگرم، عدد، بسته و ...)
    /// </summary>
    public string? UnitId { get; init; }

    public double Quantity { get; init; }
    public double? SecondaryQuantity { get; init; }
    public double Fee { get; init; }
    public double Price { get; init; }
    public double Discount { get; init; }
    public double? Tax { get; init; }
    public double? Duty { get; init; }
    public double? Addition { get; init; }
    public double NetPrice { get; init; }
}
