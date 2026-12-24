using MediatR;

namespace InvoiceService.Application.Features.Receipts.Queries.GetByQuotationId;

public sealed record GetReceiptByQuotationIdQuery(string QuotationId) : IRequest<ReceiptStatusDto?>;

public sealed record ReceiptStatusDto(string ReceiptId);
