using InvoiceService.Application.Features.Invoices.Dtos;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using MediatR;

namespace InvoiceService.Application.Features.Invoices.Commands.CreateBatch;

public sealed class CreateInvoicesBatchCommandHandler : IRequestHandler<CreateInvoicesBatchCommand, IReadOnlyCollection<InvoiceDto>>
{
    private readonly IInvoiceRepository _repository;

    public CreateInvoicesBatchCommandHandler(IInvoiceRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyCollection<InvoiceDto>> Handle(CreateInvoicesBatchCommand request, CancellationToken cancellationToken)
    {
        var drafts = request.Invoices.Select(cmd => new Invoice
        {
            CustomerId = cmd.CustomerId,
            CurrencyId = cmd.CurrencyId,
            SaleTypeId = cmd.SaleTypeId,
            AddressId = cmd.AddressId,
            Price = cmd.Price,
            Tax = cmd.Tax,
            Duty = cmd.Duty,
            Discount = cmd.Discount,
            Addition = cmd.Addition,
            NetPrice = cmd.NetPrice,
            Items = cmd.Items.Select(i => new InvoiceItem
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
        }).ToArray();

        var created = await _repository.CreateBatchAsync(drafts, cancellationToken).ConfigureAwait(false);
        return created.Select(MapToDto).ToArray();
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

