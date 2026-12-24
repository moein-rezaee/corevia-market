using InvoiceService.Application.Features.Invoices.Dtos;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using MediatR;

namespace InvoiceService.Application.Features.Invoices.Commands.Create;

public sealed class CreateInvoiceCommandHandler : IRequestHandler<CreateInvoiceCommand, InvoiceDto>
{
    private readonly IInvoiceRepository _repository;

    public CreateInvoiceCommandHandler(IInvoiceRepository repository)
    {
        _repository = repository;
    }

    public async Task<InvoiceDto> Handle(CreateInvoiceCommand request, CancellationToken cancellationToken)
    {
        var draft = new Invoice
        {
            CustomerId = request.CustomerId,
            CurrencyId = request.CurrencyId,
            SaleTypeId = request.SaleTypeId,
            AddressId = request.AddressId,
            Price = request.Price,
            Tax = request.Tax,
            Duty = request.Duty,
            Discount = request.Discount,
            Addition = request.Addition,
            NetPrice = request.NetPrice,
            Items = request.Items.Select(i => new InvoiceItem
            {
                ItemId = i.ItemId,
                StockId = i.StockId,
                TracingId = i.TracingId,
                Quantity = i.Quantity,
                SecondaryQuantity = i.SecondaryQuantity,
                Fee = i.Fee,
                Price = i.Price,
                Discount = i.Discount,
                Tax = i.Tax,
                Duty = i.Duty,
                Addition = i.Addition,
                NetPrice = i.NetPrice
            }).ToArray()
        };

        var created = await _repository.CreateAsync(draft, cancellationToken).ConfigureAwait(false);
        return MapToDto(created);
    }

    private static InvoiceDto MapToDto(Invoice invoice)
    {
        return new InvoiceDto(
            invoice.Id,
            invoice.Number,
            invoice.Date,
            invoice.QuotationId,
            invoice.OrderId,
            invoice.CustomerId,
            invoice.CurrencyId,
            invoice.Rate,
            invoice.SaleTypeId,
            invoice.AddressId,
            invoice.Price,
            invoice.Tax,
            invoice.Duty,
            invoice.Discount,
            invoice.Addition,
            invoice.NetPrice,
            invoice.IsPaid,
            invoice.StatusCode,
            invoice.Items.Select(i => new InvoiceItemDto(
                i.Id,
                i.ItemId,
                i.ItemTitle,
                i.TracingId,
                i.StockId,
                i.Quantity,
                i.SecondaryQuantity,
                i.Fee,
                i.Price,
                i.Discount,
                i.Tax,
                i.Duty,
                i.Addition,
                i.NetPrice
            )).ToArray()
        );
    }
}

