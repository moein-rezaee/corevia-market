using InvoiceService.Application.Features.Invoices.Commands.Create;
using InvoiceService.Application.Features.Invoices.Dtos;

namespace InvoiceService.Api.Contracts.Invoices;

public sealed class CreateInvoiceRequest
{
    public string CustomerId { get; init; } = string.Empty;
    public string CurrencyId { get; init; } = string.Empty;
    public string SaleTypeId { get; init; } = string.Empty;
    public string? AddressId { get; init; }
    public double Price { get; init; }
    public double? Tax { get; init; }
    public double? Duty { get; init; }
    public double Discount { get; init; }
    public double? Addition { get; init; }
    public double NetPrice { get; init; }
    public List<CreateInvoiceItemRequest> Items { get; init; } = new();

    public CreateInvoiceCommand ToCommand()
        => new(
            CustomerId,
            CurrencyId,
            SaleTypeId,
            AddressId,
            Price,
            Tax,
            Duty,
            Discount,
            Addition,
            NetPrice,
            Items.Select(i => new CreateInvoiceItemDto(
                i.ItemId,
                i.StockId,
                i.TracingId,
                i.Quantity,
                i.SecondaryQuantity,
                i.Fee,
                i.Price,
                i.Discount,
                i.Tax,
                i.Duty,
                i.Addition,
                i.NetPrice
            )).ToArray());
}

public sealed class CreateInvoiceItemRequest
{
    public string ItemId { get; init; } = string.Empty;
    public string? StockId { get; init; }
    public string? TracingId { get; init; }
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

