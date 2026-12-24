using CatalogService.Application.Common.Exceptions;
using CatalogService.Application.Features.Items.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Items.Commands.Create;

public sealed class CreateItemCommandHandler : IRequestHandler<CreateItemCommand, ItemDto>
{
    public Task<ItemDto> Handle(CreateItemCommand request, CancellationToken cancellationToken)
    {
        throw new NotImplementedFeatureException("Item creation is not supported yet.");
    }
}
