using InvoiceService.Application.Common.Pagination;
using InvoiceService.Application.Features.Invoices.Dtos;
using InvoiceService.Domain.Entities;
using InvoiceService.Domain.Ports;
using MediatR;

namespace InvoiceService.Application.Features.Invoices.Queries.GetPaged;

public sealed class GetInvoicesPagedQueryHandler : IRequestHandler<GetInvoicesPagedQuery, PagedResponse<InvoiceDto>>
{
    private readonly IInvoiceRepository _repository;

    public GetInvoicesPagedQueryHandler(IInvoiceRepository repository)
    {
        _repository = repository;
    }

    public async Task<PagedResponse<InvoiceDto>> Handle(GetInvoicesPagedQuery request, CancellationToken cancellationToken)
    {
        if (request.ForceRefresh)
        {
            await _repository.RefreshAsync(cancellationToken).ConfigureAwait(false);
        }

        var (items, totalCount) = await _repository.GetPagedAsync(
            request.CustomerId,
            request.OrderId,
            request.IsPaid,
            request.FromDate,
            request.ToDate,
            request.PageNumber,
            request.PageSize,
            cancellationToken).ConfigureAwait(false);

        var dtos = items.Select(MapToDto).ToArray();
        return new PagedResponse<InvoiceDto>(dtos, request.PageNumber, request.PageSize, totalCount);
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
