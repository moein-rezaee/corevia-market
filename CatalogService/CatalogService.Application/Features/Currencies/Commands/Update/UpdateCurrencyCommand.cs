using CatalogService.Application.Features.Currencies.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Currencies.Commands.Update;

public sealed record UpdateCurrencyCommand(string Id, string Title, bool IsMain, int PrecisionCount) : IRequest<CurrencyDto>;
