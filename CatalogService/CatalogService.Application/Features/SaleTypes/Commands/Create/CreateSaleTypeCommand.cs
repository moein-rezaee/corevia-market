using CatalogService.Application.Features.SaleTypes.Dtos;
using CatalogService.Domain.Entities;
using MediatR;

namespace CatalogService.Application.Features.SaleTypes.Commands.Create;

public sealed record CreateSaleTypeCommand(string Title, SaleTypeMarket Market, bool IsAvailable) : IRequest<SaleTypeDto>;
