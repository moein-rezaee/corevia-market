using System.Threading;
using System.Threading.Tasks;
using CatalogService.Application.Common.Exceptions;
using CatalogService.Application.Features.Prices.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Prices.Commands.Update;

public sealed class UpdatePriceCommandHandler : IRequestHandler<UpdatePriceCommand, PriceDto>
{
    public Task<PriceDto> Handle(UpdatePriceCommand request, CancellationToken cancellationToken)
    {
        throw new NotImplementedFeatureException("Price update is not supported yet.");
    }
}
