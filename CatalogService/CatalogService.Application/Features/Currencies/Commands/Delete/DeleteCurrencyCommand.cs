using MediatR;

namespace CatalogService.Application.Features.Currencies.Commands.Delete;

public sealed record DeleteCurrencyCommand(string Id) : IRequest;
