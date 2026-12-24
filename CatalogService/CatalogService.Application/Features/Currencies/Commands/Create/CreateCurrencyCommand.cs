using CatalogService.Application.Features.Currencies.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Currencies.Commands.Create;

public sealed record CreateCurrencyCommand(string Title, bool IsMain, int PrecisionCount) : IRequest<CurrencyDto>;
