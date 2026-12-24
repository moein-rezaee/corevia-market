using InvoiceService.Application.Features.Invoices.Dtos;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using MediatR;

namespace InvoiceService.Application.Features.Invoices.Queries.GetById;

public sealed class GetInvoiceByIdQueryHandler : IRequestHandler<GetInvoiceByIdQuery, InvoiceDto?>
{
    private readonly IInvoiceRepository _repository;

    public GetInvoiceByIdQueryHandler(IInvoiceRepository repository)
    {
        _repository = repository;
    }

    public async Task<InvoiceDto?> Handle(GetInvoiceByIdQuery request, CancellationToken cancellationToken)
    {
        var invoice = await _repository.GetByIdWithItemsAsync(request.Id, cancellationToken).ConfigureAwait(false);
        return invoice is null ? null : MapToDto(invoice);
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
