using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CacheExtension.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SepidarExtension.Services;
using SepidarGateway.Domain.Interfaces;
using SepidarGateway.Domain.Models;
using SepidarGateway.Infrastructure.Http;

namespace SepidarGateway.Infrastructure.Handlers;

public class SepidarHeadersHandler : DelegatingHandler
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly PublicKeyProcessor _pk;
    private readonly ILogger<SepidarHeadersHandler> _logger;
    private readonly ICurlBuilder _curlBuilder;
    private static readonly SemaphoreSlim ReloginGate = new(1, 1);

    private static readonly HashSet<string> NoSessionPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/v1/api/General/GenerationVersion",
        "/api/General/GenerationVersion"
    };

    public SepidarHeadersHandler(IServiceScopeFactory scopeFactory, ILogger<SepidarHeadersHandler> logger, ICurlBuilder curlBuilder)
    {
        _scopeFactory = scopeFactory;
        _pk = new PublicKeyProcessor();
        _logger = logger;
        _curlBuilder = curlBuilder;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var rawPath = request.RequestUri?.AbsolutePath ?? string.Empty;
        var normalizedPath = NormalizePath(rawPath);

        if (NoSessionPaths.Contains(normalizedPath))
        {
            _logger.LogDebug("Skipping Sepidar session injection for {Method} {Path}.", request.Method, normalizedPath);
            return await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        }

        _logger.LogInformation("SepidarHeadersHandler executing for {Method} {Path}.", request.Method, normalizedPath);

        using var scope = _scopeFactory.CreateScope();
        var cache = scope.ServiceProvider.GetRequiredService<ICacheService>();

        var session = await cache.GetDecryptedAsync<SepidarSession>("Sepidar:Session", cancellationToken).ConfigureAwait(false);
        if (session is null)
        {
            _logger.LogWarning("Sepidar session not found for downstream request {Method} {Path}.", request.Method, normalizedPath);
            var content = new StringContent(
                JsonSerializer.Serialize(new { message = "ابتدا دستگاه را رجیستر و لاگین کنید." }),
                Encoding.UTF8,
                "application/json");
            return new HttpResponseMessage(HttpStatusCode.BadRequest) { Content = content };
        }

        if (!TryBuildRsaParams(session, out var rsaParams))
        {
            _logger.LogWarning("Failed to build RSA parameters from cached session for downstream request {Method} {Path}.", request.Method, normalizedPath);
            var content = new StringContent(
                JsonSerializer.Serialize(new { message = "کلید عمومی نامعتبر است. رجیستر را بررسی کنید." }),
                Encoding.UTF8,
                "application/json");
            return new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = content };
        }

        var arbitrary = Guid.NewGuid();
        var encArbitrary = _pk.EncryptGuidArbitraryCode(arbitrary, rsaParams);

        request.Headers.Remove("GenerationVersion");
        request.Headers.Add("GenerationVersion", session.GenerationVersion.ToString());
        request.Headers.Remove("IntegrationID");
        request.Headers.Add("IntegrationID", session.IntegrationID.ToString());
        request.Headers.Remove("ArbitraryCode");
        request.Headers.Add("ArbitraryCode", arbitrary.ToString());
        request.Headers.Remove("EncArbitraryCode");
        request.Headers.Add("EncArbitraryCode", encArbitrary);

        if (!string.IsNullOrWhiteSpace(session.Authorization))
        {
            request.Headers.Remove("Authorization");
            request.Headers.Add("Authorization", session.Authorization!);
        }

        _logger.LogInformation("Injected Sepidar headers for downstream request {Method} {Path}.", request.Method, normalizedPath);

        var requestForRetry = await CloneRequestAsync(request, cancellationToken).ConfigureAwait(false);

        await LogDownstreamCurlAsync(request, cancellationToken).ConfigureAwait(false);

        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);

        if (response.StatusCode != HttpStatusCode.Unauthorized || requestForRetry is null)
        {
            return response;
        }

        _logger.LogWarning(
            "Downstream Sepidar request {Method} {Path} returned 401; attempting a single automatic re-login with the cached device serial.",
            request.Method,
            normalizedPath);

        var refreshedSession = await TryRefreshSessionAsync(scope.ServiceProvider, session.Serial, session.Authorization, cancellationToken).ConfigureAwait(false);
        if (refreshedSession is null || !TryBuildRsaParams(refreshedSession, out var refreshedRsaParams))
        {
            _logger.LogWarning("Automatic Sepidar re-login did not produce a usable session; returning the original 401 response for {Method} {Path}.", request.Method, normalizedPath);
            requestForRetry.Dispose();
            return response;
        }

        var retryArbitrary = Guid.NewGuid();
        var retryEncArbitrary = _pk.EncryptGuidArbitraryCode(retryArbitrary, refreshedRsaParams);

        requestForRetry.Headers.Remove("GenerationVersion");
        requestForRetry.Headers.Add("GenerationVersion", refreshedSession.GenerationVersion.ToString());
        requestForRetry.Headers.Remove("IntegrationID");
        requestForRetry.Headers.Add("IntegrationID", refreshedSession.IntegrationID.ToString());
        requestForRetry.Headers.Remove("ArbitraryCode");
        requestForRetry.Headers.Add("ArbitraryCode", retryArbitrary.ToString());
        requestForRetry.Headers.Remove("EncArbitraryCode");
        requestForRetry.Headers.Add("EncArbitraryCode", retryEncArbitrary);
        requestForRetry.Headers.Remove("Authorization");
        if (!string.IsNullOrWhiteSpace(refreshedSession.Authorization))
        {
            requestForRetry.Headers.Add("Authorization", refreshedSession.Authorization!);
        }

        _logger.LogInformation("Retrying downstream Sepidar request {Method} {Path} after automatic re-login.", request.Method, normalizedPath);
        response.Dispose();
        return await base.SendAsync(requestForRetry, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Re-registers/logs in using the same already-approved device serial (no new registration
    /// code needed) and refreshes the cached session. Sepidar rejects the request itself
    /// (e.g. HTTP 412 device mismatch) when the serial is no longer valid on their side; that
    /// case cannot self-heal and needs a new device registration code from the operator.
    /// </summary>
    private async Task<SepidarSession?> TryRefreshSessionAsync(IServiceProvider services, string serial, string? staleAuthorization, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(serial))
        {
            return null;
        }

        await ReloginGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var cache = services.GetRequiredService<ICacheService>();

            // Another concurrent request may have already refreshed the session while we were
            // waiting on the gate. Only trust the cached session as "already refreshed" if its
            // Authorization actually changed from the one that just failed with 401 -- the
            // session always has *some* non-empty Authorization even when it is the stale,
            // rejected one, so checking for non-empty alone would skip the real re-login.
            var current = await cache.GetDecryptedAsync<SepidarSession>("Sepidar:Session", cancellationToken).ConfigureAwait(false);
            if (current is not null &&
                !string.IsNullOrWhiteSpace(current.Authorization) &&
                !string.Equals(current.Authorization, staleAuthorization, StringComparison.Ordinal))
            {
                return current;
            }

            var sepidarService = services.GetRequiredService<ISepidarService>();
            await sepidarService.RegisterDeviceAndLoginAsync(serial, cancellationToken).ConfigureAwait(false);

            return await cache.GetDecryptedAsync<SepidarSession>("Sepidar:Session", cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            var bodySnippet = ex.Data.Contains("BodySnippet") ? ex.Data["BodySnippet"] as string : null;
            _logger.LogError(ex, "Automatic Sepidar re-login for serial {Serial} failed. ResponseBody: {ResponseBody}", serial, bodySnippet ?? "(none)");
            return null;
        }
        finally
        {
            ReloginGate.Release();
        }
    }

    private static async Task<HttpRequestMessage?> CloneRequestAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            var clone = new HttpRequestMessage(request.Method, request.RequestUri)
            {
                Version = request.Version
            };

            foreach (var header in request.Headers)
            {
                clone.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            if (request.Content is not null)
            {
                var bytes = await request.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
                clone.Content = new ByteArrayContent(bytes);
                foreach (var header in request.Content.Headers)
                {
                    clone.Content.Headers.TryAddWithoutValidation(header.Key, header.Value);
                }
            }

            return clone;
        }
        catch
        {
            // A body that cannot be buffered/cloned (e.g. a one-shot stream) simply disables retry.
            return null;
        }
    }

    private static bool TryBuildRsaParams(SepidarSession session, out RSAParameters rsa)
    {
        try
        {
            rsa = default;
            if (!string.IsNullOrWhiteSpace(session.RsaModulusB64) && !string.IsNullOrWhiteSpace(session.RsaExponentB64))
            {
                rsa = new RSAParameters
                {
                    Modulus = Convert.FromBase64String(session.RsaModulusB64!),
                    Exponent = Convert.FromBase64String(session.RsaExponentB64!)
                };
                return true;
            }

            if (!string.IsNullOrWhiteSpace(session.PublicKeyXml))
            {
                var pk = new PublicKeyProcessor();
                var (mod, exp) = pk.TryParseRsaXml(session.PublicKeyXml!);
                if (!string.IsNullOrWhiteSpace(mod) && !string.IsNullOrWhiteSpace(exp))
                {
                    rsa = new RSAParameters
                    {
                        Modulus = Convert.FromBase64String(mod),
                        Exponent = Convert.FromBase64String(exp)
                    };
                    return true;
                }
            }
        }
        catch
        {
            // ignore parse errors
        }

        rsa = default;
        return false;
    }

    private static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return string.Empty;
        return path.TrimEnd('/');
    }

    private async Task LogDownstreamCurlAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!_logger.IsEnabled(LogLevel.Debug)) return;

        try
        {
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var header in request.Headers)
            {
                headers[header.Key] = string.Join(", ", header.Value);
            }

            if (request.Content?.Headers is not null)
            {
                foreach (var header in request.Content.Headers)
                {
                    headers[header.Key] = string.Join(", ", header.Value);
                }
            }

            if (headers.TryGetValue("Authorization", out var auth) && !string.IsNullOrWhiteSpace(auth))
            {
                headers["Authorization"] = MaskAuthorization(auth);
            }

            string? bodyJson = null;
            if (request.Content is StringContent stringContent)
            {
                bodyJson = await stringContent.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            }

            var uri = request.RequestUri?.ToString() ?? string.Empty;
            var curl = _curlBuilder.Build(uri, headers, bodyJson, request.Method);
            _logger.LogDebug("Downstream curl ready: {Curl}", curl);
        }
        catch (Exception ex)
        {
            _logger.LogDebug(ex, "Failed to log downstream curl request.");
        }
    }

    private static string MaskAuthorization(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return value;
        const string bearerPrefix = "Bearer ";
        if (value.StartsWith(bearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            var token = value[bearerPrefix.Length..];
            if (token.Length <= 4)
            {
                return bearerPrefix + "***";
            }
            return bearerPrefix + token[..4] + "...";
        }

        if (value.Length <= 6) return "***";
        return value[..3] + "...";
    }
}
