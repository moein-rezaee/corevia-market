using System.Globalization;
using System.Text.Json.Nodes;
using CacheExtension.Abstractions;
using Microsoft.Extensions.Configuration;
using SepidarExtension.Interfaces;
using SepidarExtension.Services;
using SepidarGateway.Domain.Interfaces;
using SepidarGateway.Domain.Models;

namespace SepidarGateway.Application.Services;

public sealed class SepidarService : ISepidarService
{
    private readonly IConfiguration _configuration;
    private readonly ICacheService _cacheService;
    private readonly ISepidarClient _sepidarClient;

    public SepidarService(IConfiguration configuration, ICacheService cacheService, ISepidarClient sepidarClient)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _cacheService = cacheService ?? throw new ArgumentNullException(nameof(cacheService));
        _sepidarClient = sepidarClient ?? throw new ArgumentNullException(nameof(sepidarClient));
    }

    public async Task<JsonObject> RegisterDeviceAndLoginAsync(string serial, CancellationToken cancellationToken = default)
    {
        var options = BuildOptions(serial);

        var register = await _sepidarClient.RegisterAsync(options, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("پاسخ رجیستر دستگاه خالی است.");

        var login = await _sepidarClient.LoginAsync(options, register, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidOperationException("پاسخ لاگین کاربر خالی است.");

        await TryPersistSessionAsync(serial, options, register, login, cancellationToken).ConfigureAwait(false);

        var response = new JsonObject
        {
            ["Register"] = register.DeepClone(),
            ["GenerationVersion"] = options.GenerationVersion
        };

        var loginClone = login.DeepClone();
        if (loginClone is JsonObject loginObj)
        {
            loginObj.Remove("IntegrationID");
            loginObj.Remove("Authorization");
            response["Login"] = loginObj;
        }
        else
        {
            response["Login"] = loginClone;
        }

        try
        {
            var integrationId = TryGetInt(register["IntegrationID"]) ?? TryGetInt(login["IntegrationID"]);
            if (integrationId.HasValue)
            {
                response["IntegrationID"] = integrationId.Value;
            }
        }
        catch
        {
            // ignore parsing errors
        }

        try
        {
            var authorization = TryGetString(login["Authorization"]);
            if (!string.IsNullOrWhiteSpace(authorization))
            {
                response["Authorization"] = authorization;
            }
        }
        catch
        {
            // ignore parsing errors
        }

        return response;
    }

    private SepidarClientOptions BuildOptions(string serial)
    {
        var baseUrl = _configuration["Sepidar:BaseUrl"]
            ?? _configuration["SEPIDAR_BASE_URL"]
            ?? throw new InvalidOperationException("Sepidar:BaseUrl تنظیم نشده است.");
        var registerEndpoint = _configuration.GetValue<string>("Sepidar:RegisterDevice:Endpoint") ?? "/api/Devices/Register";
        var usersLoginEndpoint = _configuration.GetValue<string>("Sepidar:UsersLogin:Endpoint") ?? "/api/users/login";
        var integrationLen = _configuration.GetValue<int?>("Sepidar:RegisterDevice:IntegrationIdLength") ?? 4;
        var generationVersion = _configuration.GetValue<int?>("Sepidar:GenerationVersion") ?? 112;
        var username = _configuration["LOGIN_USERNAME"] ?? string.Empty;
        var password = _configuration["LOGIN_PASSWORD"] ?? string.Empty;

        return new SepidarClientOptions
        {
            BaseUrl = baseUrl,
            RegisterEndpoint = registerEndpoint,
            UsersLoginEndpoint = usersLoginEndpoint,
            IntegrationIdLength = integrationLen,
            GenerationVersion = generationVersion,
            Serial = serial?.Trim() ?? string.Empty,
            Username = username,
            Password = password
        };
    }

    private async Task TryPersistSessionAsync(
        string serial,
        SepidarClientOptions options,
        JsonObject register,
        JsonObject login,
        CancellationToken cancellationToken)
    {
        try
        {
            string? mod = null;
            string? exp = null;
            string? xml = null;

            if (register["PublicKey"] is JsonObject pk)
            {
                mod = TryGetString(pk["Modulus"]);
                exp = TryGetString(pk["Exponent"]);
            }

            xml = TryGetString(register["PublicKeyXml"]);

            var auth = TryGetString(login["Authorization"]);

            var integrationId = TryGetInt(register["IntegrationID"]) ?? TryGetInt(login["IntegrationID"]) ?? 0;

            var session = new SepidarSession
            {
                Serial = serial,
                IntegrationID = integrationId,
                GenerationVersion = options.GenerationVersion,
                PublicKeyXml = xml,
                RsaModulusB64 = mod,
                RsaExponentB64 = exp,
                Authorization = auth
            };

            // Persist session securely with a long-lived TTL (effectively persistent)
            var ttl = TimeSpan.FromDays(365);
            await _cacheService.SetEncryptedAsync("Sepidar:Session", session, ttl, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // ignore cache failures
        }
    }

    private static int? TryGetInt(JsonNode? node)
    {
        if (node is null) return null;
        if (node is JsonValue value)
        {
            if (value.TryGetValue(out int direct)) return direct;
            if (value.TryGetValue(out long asLong))
            {
                if (asLong > int.MaxValue || asLong < int.MinValue) return null;
                return (int)asLong;
            }

            if (value.TryGetValue(out string? asString) && int.TryParse(asString, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                return parsed;
            }
        }
        return null;
    }

    private static string? TryGetString(JsonNode? node)
    {
        if (node is null) return null;
        if (node is JsonValue value)
        {
            if (value.TryGetValue(out string? asString) && !string.IsNullOrWhiteSpace(asString))
            {
                return asString;
            }

            if (value.TryGetValue(out int asInt))
            {
                return asInt.ToString(CultureInfo.InvariantCulture);
            }

            if (value.TryGetValue(out long asLong))
            {
                return asLong.ToString(CultureInfo.InvariantCulture);
            }
        }
        return null;
    }
}
