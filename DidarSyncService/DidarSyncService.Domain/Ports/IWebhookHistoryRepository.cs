using DidarSyncService.Domain.Entities;

namespace DidarSyncService.Domain.Ports;

public interface IWebhookHistoryRepository
{
    Task<WebhookHistory> AddAsync(WebhookHistory history, CancellationToken cancellationToken = default);
    Task<WebhookHistory> UpdateAsync(WebhookHistory history, CancellationToken cancellationToken = default);
    Task<WebhookHistory?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
}
