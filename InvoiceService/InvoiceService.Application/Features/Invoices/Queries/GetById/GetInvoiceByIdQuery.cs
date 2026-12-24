using InvoiceService.Application.Features.Invoices.Dtos;
using MediatR;

namespace InvoiceService.Application.Features.Invoices.Queries.GetById;

public sealed record GetInvoiceByIdQuery(string Id) : IRequest<InvoiceDto?>;

