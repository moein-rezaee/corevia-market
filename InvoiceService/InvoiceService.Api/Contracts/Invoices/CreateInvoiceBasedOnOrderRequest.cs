using InvoiceService.Application.Features.Invoices.Commands.BasedOnOrder;

namespace InvoiceService.Api.Contracts.Invoices;

public sealed class CreateInvoiceBasedOnOrderRequest
{
    public string OrderId { get; init; } = string.Empty;

    public CreateInvoiceBasedOnOrderCommand ToCommand()
        => new(OrderId);
}

