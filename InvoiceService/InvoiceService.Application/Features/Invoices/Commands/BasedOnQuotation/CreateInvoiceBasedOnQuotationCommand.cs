using InvoiceService.Application.Features.Invoices.Dtos;
using MediatR;

namespace InvoiceService.Application.Features.Invoices.Commands.BasedOnQuotation;

public sealed record CreateInvoiceBasedOnQuotationCommand(string QuotationId) : IRequest<InvoiceDto>;

