using CatalogService.Application.Features.SaleTypes.Dtos;
using CatalogService.Application.Features.Items.Dtos;
using CatalogService.Application.Features.Currencies.Dtos;
using CatalogService.Application.Features.Units.Dtos;

namespace CatalogService.Application.Features.Prices.Dtos;

public sealed record PriceDto(
    string Id,
    SaleTypeDto? SaleType,
    ItemDto? Item,
    string? TracingId,
    CurrencyDto? Currency,
    UnitDto? Unit,
    decimal Fee,
    string? CustomerCategoryId,
    bool CanChangeInvoiceFee,
    bool CanChangeInvoiceDiscount,
    decimal? UpperMargin,
    decimal? LowerMargin,
    decimal AdditionRate);
