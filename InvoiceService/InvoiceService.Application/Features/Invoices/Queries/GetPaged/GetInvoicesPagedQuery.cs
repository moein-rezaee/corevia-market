using InvoiceService.Application.Common.Pagination;
using InvoiceService.Application.Features.Invoices.Dtos;
using MediatR;

namespace InvoiceService.Application.Features.Invoices.Queries.GetPaged;

public sealed record GetInvoicesPagedQuery(
    string? CustomerId,
    string? OrderId,
    bool? IsPaid,
    DateTimeOffset? FromDate,
    DateTimeOffset? ToDate,
    int PageNumber = 1,
    int PageSize = 20,
    bool ForceRefresh = false) : IRequest<PagedResponse<InvoiceDto>>;
