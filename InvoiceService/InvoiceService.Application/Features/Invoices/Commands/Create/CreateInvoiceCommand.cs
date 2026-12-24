using InvoiceService.Application.Features.Invoices.Dtos;
using MediatR;

namespace InvoiceService.Application.Features.Invoices.Commands.Create;

public sealed record CreateInvoiceCommand(
    string CustomerId,
    string CurrencyId,
    string SaleTypeId,
    string? AddressId,
    double Price,
    double? Tax,
    double? Duty,
    double Discount,
    double? Addition,
    double NetPrice,
    IReadOnlyCollection<CreateInvoiceItemDto> Items) : IRequest<InvoiceDto>;

