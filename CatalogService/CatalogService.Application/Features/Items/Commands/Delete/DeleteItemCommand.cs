using MediatR;

namespace CatalogService.Application.Features.Items.Commands.Delete;

public sealed record DeleteItemCommand(string Id) : IRequest;
