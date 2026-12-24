using InvoiceService.Application.Features.Invoices.Dtos;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using MediatR;

namespace InvoiceService.Application.Features.Invoices.Commands.BasedOnQuotation;

public sealed class CreateInvoiceBasedOnQuotationCommandHandler : IRequestHandler<CreateInvoiceBasedOnQuotationCommand, InvoiceDto>
{
    private readonly IInvoiceRepository _repository;

    public CreateInvoiceBasedOnQuotationCommandHandler(IInvoiceRepository repository)
    {
        _repository = repository;
    }

    public async Task<InvoiceDto> Handle(CreateInvoiceBasedOnQuotationCommand request, CancellationToken cancellationToken)
    {
        var created = await _repository.CreateBasedOnQuotationAsync(request.QuotationId, cancellationToken).ConfigureAwait(false);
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

