using InvoiceService.Application.Features.Invoices.Commands.Create;
using InvoiceService.Application.Features.Invoices.Commands.CreateBatch;
using InvoiceService.Application.Features.Invoices.Dtos;

namespace InvoiceService.Api.Contracts.Invoices;

public sealed class CreateInvoicesBatchRequest
{
    public List<CreateInvoiceRequest> Invoices { get; init; } = new();

    public CreateInvoicesBatchCommand ToCommand()
        => new(Invoices.Select(i => i.ToCommand()).ToArray());
}
