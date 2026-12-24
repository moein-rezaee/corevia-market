using System;
using CatalogService.Domain.Entities;
using CatalogService.Infrastructure.Sepidar.Helpers;
using CatalogService.Infrastructure.Sepidar.Models;
using ErrorHandling.Core.Exceptions;

namespace CatalogService.Infrastructure.Sepidar.Mappers;

internal static class SaleTypeMapper
{
    public static SaleType ToDomain(SepidarSaleTypeResponse response)
        => new()
        {
            Id = SepidarBusinessId.SaleType(response.SaleTypeID),
            Title = response.Title,
            Market = MapMarket(response.Market),
            IsAvailable = response.IsAvailable
        };

    private static SaleTypeMarket MapMarket(int market)
    {
        if (Enum.IsDefined(typeof(SaleTypeMarket), market))
        {
            return (SaleTypeMarket)market;
        }

        throw new ExternalServiceException($"Unknown sale type market value '{market}' received from Sepidar.");
    }
}
