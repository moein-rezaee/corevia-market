using InvoiceService.Application.Features.Invoices.Dtos;
using MediatR;

namespace InvoiceService.Application.Features.Invoices.Commands.BasedOnOrder;

public sealed record CreateInvoiceBasedOnOrderCommand(string OrderId) : IRequest<InvoiceDto>;

