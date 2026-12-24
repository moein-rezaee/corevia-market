using InvoiceService.Application.Common.Pagination;
using InvoiceService.Application.Features.Invoices.Dtos;
using InvoiceService.Domain.ValueObjects;
using MediatR;

namespace InvoiceService.Application.Features.Invoices.Queries.GetPurchaseAnalysis;

public sealed record GetPurchaseAnalysisQuery(
    string CustomerId,
    TimeframeFilter Timeframe,
    int PageNumber,
    int PageSize) : IRequest<PagedResponse<PurchaseAnalysisDto>>;
