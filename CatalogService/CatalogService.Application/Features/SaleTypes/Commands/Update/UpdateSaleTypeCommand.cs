using CatalogService.Application.Features.SaleTypes.Dtos;
using CatalogService.Domain.Entities;
using MediatR;

namespace CatalogService.Application.Features.SaleTypes.Commands.Update;

public sealed record UpdateSaleTypeCommand(string Id, string Title, SaleTypeMarket Market, bool IsAvailable) : IRequest<SaleTypeDto>;
