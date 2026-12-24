using CatalogService.Application.Common.Exceptions;
using CatalogService.Application.Features.Items.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Items.Commands.Update;

public sealed class UpdateItemCommandHandler : IRequestHandler<UpdateItemCommand, ItemDto>
{
    public Task<ItemDto> Handle(UpdateItemCommand request, CancellationToken cancellationToken)
    {
        throw new NotImplementedFeatureException("Item update is not supported yet.");
    }
}
