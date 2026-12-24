using OrderService.Application.Features.Orders.Commands.Create;
using OrderService.Domain.Entities;

namespace OrderService.Api.Contracts.Orders;

public sealed class CreateMyOrderRequest
{
    public Guid? BasketId { get; init; }
    public string? StockId { get; init; }
    public string? CurrencyId { get; init; }
    public string? SaleTypeId { get; init; }
    public string? AddressId { get; init; }
    public DeliveryMethod? DeliveryMethod { get; init; }
    public PaymentMethod? PaymentMethod { get; init; }
    public decimal TotalAmount { get; init; }
    public IReadOnlyCollection<CreateOrderItemRequest> Items { get; init; } = Array.Empty<CreateOrderItemRequest>();

    public CreateOrderCommand ToCommand(string userId, string? phoneNumber, string customerId)
        => new(
            UserId: userId,
            PhoneNumber: phoneNumber,
            BasketId: BasketId,
            CustomerId: customerId,
            CustomerPhone: null,
            CustomerEmail: null,
            CustomerFirstName: null,
            CustomerLastName: null,
            CustomerNationalId: null,
            CustomerCode: null,
            CustomerLookupFields: null,
            Description: null,
            BillingAddress: null,
            BillingCity: null,
            BillingState: null,
            BillingPostcode: null,
            StockId: StockId,
            CurrencyId: CurrencyId,
            SaleTypeId: SaleTypeId,
            AddressId: AddressId,
            DeliveryMethod: DeliveryMethod,
            PaymentMethod: PaymentMethod,
            TotalAmount: TotalAmount,
            Items: Items.Select(i => new CreateOrderItemCommand(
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
