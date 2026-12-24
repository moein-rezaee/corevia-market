using DidarSyncService.Domain.Ports;

namespace DidarSyncService.Application.Contracts;

public interface ISepidarOrderDispatcher
{
    Task<SepidarOrderDispatchResult> CreateOrderAsync(
        DidarOrderSyncInput input,
        CancellationToken cancellationToken = default);
}
