using CatalogService.Application.Features.Items.Dtos;
using CatalogService.Domain.Entities;
using MediatR;

namespace CatalogService.Application.Features.Items.Commands.Update;

public sealed record UpdateItemCommand(
    string Id,
    string Title,
    string Code,
    string? Barcode,
    bool IsActive,
    bool IsSellable,
    ItemType Type,
    string? PrimaryUnitId,
    string? SecondaryUnitId,
    decimal? UnitsRatio,
    bool IsUnitRatioConstant,
    decimal? Weight,
    decimal? Volume,
    decimal? ConsumerFee,
    bool IsTaxExempt,
    decimal? TaxRate,
    decimal? DutyRate,
    bool BrokerSellable,
    string? SaleGroupId,
    string? CodingGroupId,
    string? PurchaseGroupId) : IRequest<ItemDto>;
