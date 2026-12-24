using EventBus.Abstractions;
using Microsoft.Extensions.Options;
using ServiceAuthExtension.Abstractions;
using ServiceAuthExtension.Core.Options;

namespace ServiceAuthExtension.Core.EventAuth;

internal sealed class ServiceEventAuthTokenProvider : IEventAuthTokenProvider
{
    private readonly IServiceTokenProvider _serviceTokenProvider;
    private readonly IOptions<ServiceAuthOptions> _options;

    public ServiceEventAuthTokenProvider(IServiceTokenProvider serviceTokenProvider, IOptions<ServiceAuthOptions> options)
    {
        _serviceTokenProvider = serviceTokenProvider;
        _options = options;
    }

    public async Task<string?> GetTokenAsync(EventAuthContext context, CancellationToken cancellationToken = default)
    {
        var options = _options.Value;
        if (!options.EventAuthEnabled)
        {
            return null;
        }

        var scope = string.IsNullOrWhiteSpace(options.Scope) ? null : options.Scope;
        return await _serviceTokenProvider.GetTokenAsync(scope, cancellationToken).ConfigureAwait(false);
    }
}
