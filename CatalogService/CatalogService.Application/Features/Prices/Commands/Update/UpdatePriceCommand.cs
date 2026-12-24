using CatalogService.Application.Features.Prices.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Prices.Commands.Update;

public sealed record UpdatePriceCommand(
    string Id,
    string SaleTypeId,
    string ItemId,
    string? TracingId,
    string CurrencyId,
    string UnitId,
    decimal Fee,
    string? CustomerCategoryId,
    bool CanChangeInvoiceFee,
    bool CanChangeInvoiceDiscount,
    decimal? UpperMargin,
    decimal? LowerMargin,
    decimal AdditionRate) : IRequest<PriceDto>;
