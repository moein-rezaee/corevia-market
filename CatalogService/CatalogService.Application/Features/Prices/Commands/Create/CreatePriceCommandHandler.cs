using System.Threading;
using System.Threading.Tasks;
using CatalogService.Application.Common.Exceptions;
using CatalogService.Application.Features.Prices.Dtos;
using MediatR;

namespace CatalogService.Application.Features.Prices.Commands.Create;

public sealed class CreatePriceCommandHandler : IRequestHandler<CreatePriceCommand, PriceDto>
{
    public Task<PriceDto> Handle(CreatePriceCommand request, CancellationToken cancellationToken)
    {
        throw new NotImplementedFeatureException("Price creation is not supported yet.");
    }
}
