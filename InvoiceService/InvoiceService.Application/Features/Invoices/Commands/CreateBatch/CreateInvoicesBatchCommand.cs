using InvoiceService.Application.Features.Invoices.Commands.Create;
using InvoiceService.Application.Features.Invoices.Dtos;
using MediatR;

namespace InvoiceService.Application.Features.Invoices.Commands.CreateBatch;

public sealed record CreateInvoicesBatchCommand(
    IReadOnlyCollection<CreateInvoiceCommand> Invoices) : IRequest<IReadOnlyCollection<InvoiceDto>>;

