using CustomerService.Domain.Ports;
using DataSyncExtension.Abstractions;
using Microsoft.Extensions.Logging;

namespace CustomerService.Infrastructure.SyncJobs;

internal sealed class AdministrativeDivisionsWarmupJob : IDataSyncJob
{
    private readonly ICustomerSyncService _syncService;
    private readonly ILogger<AdministrativeDivisionsWarmupJob> _logger;

    public AdministrativeDivisionsWarmupJob(ICustomerSyncService syncService, ILogger<AdministrativeDivisionsWarmupJob> logger)
    {
        _syncService = syncService;
        _logger = logger;
    }

    public string Name => "AdministrativeDivisionsWarmup";

    public TimeSpan DefaultInterval => TimeSpan.FromHours(12);

    public async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Executing administrative divisions cache warmup job");
        await _syncService.SyncAdministrativeDivisionsAsync(cancellationToken).ConfigureAwait(false);
    }
}
