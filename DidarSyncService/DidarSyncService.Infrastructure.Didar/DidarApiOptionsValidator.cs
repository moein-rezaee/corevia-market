using DidarSyncService.Application.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace DidarSyncService.Infrastructure.Didar;

internal sealed class DidarApiOptionsValidator(IHostEnvironment environment) : IValidateOptions<DidarApiOptions>
{
    public ValidateOptionsResult Validate(string? name, DidarApiOptions options)
    {
        if (!environment.IsProduction())
        {
            return ValidateOptionsResult.Success;
        }

        if (options.AllowAllOrderStatuses)
        {
            return ValidateOptionsResult.Fail("DidarApi:AllowAllOrderStatuses cannot be enabled in production.");
        }

        var hasReadinessStatuses = options.ApprovedInvoiceStatuses.Any(status => !string.IsNullOrWhiteSpace(status));
        return hasReadinessStatuses
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail("DidarApi:ApprovedInvoiceStatuses must define at least one production approved invoice status.");
    }
}
