using System.Collections.Generic;
using OrderService.Domain.Entities;

namespace OrderService.Infrastructure.Cache;

internal sealed class OrderSnapshot
{
    public IReadOnlyCollection<Order> Orders { get; init; } = Array.Empty<Order>();
}

