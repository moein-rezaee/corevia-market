using System;
using System.Collections.Generic;

namespace OrderService.Api.Contracts.Orders;

public sealed class OrderStatusBatchRequest
{
    public IReadOnlyCollection<Guid> Ids { get; init; } = Array.Empty<Guid>();
}

