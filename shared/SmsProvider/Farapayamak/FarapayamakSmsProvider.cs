using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SmsExtension.Core;
using SmsExtension.Abstractions;
using Farapayamak;

namespace SmsExtension.Provider.Farapayamak;

public class FarapayamakSmsProvider : ISmsProvider
{
    private const string BaseServiceNumberUrl = "https://rest.payamak-panel.com/api/SendSMS/BaseServiceNumber";
    private const string BaseServiceNumberScheduleUrl = "https://rest.payamak-panel.com/api/SendSMS/BaseServiceNumberSchedule";
    private static readonly HttpClient HttpClient = new();
    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    private static readonly IReadOnlyDictionary<long, string> ErrorCodeMessages = new Dictionary<long, string>
    {
        [110] = "Farapayamak requires API key instead of password",
        [109] = "Farapayamak requires IP allowlist configuration",
        [108] = "Farapayamak blocked this IP due to failed API attempts",
        [19] = "Farapayamak daily API quota exceeded",
        [18] = "Invalid mobile number",
        [12] = "Account documents are incomplete",
        [11] = "Message not sent",
        [10] = "Message contains blocked content or link in template variables",
        [9] = "Scheduled send time has passed",
        [8] = "Invalid send format or scheduled time window",
        [7] = "Sender number not found or message contains filtered words",
        [6] = "Farapayamak internal/server update error",
        [5] = "Template variables do not match the approved template",
        [4] = "Template code is invalid or not approved",
        [3] = "Sender line is not defined",
        [2] = "Insufficient credit or invalid recipient count/bodyId format",
        [1] = "Access to this API is disabled",
        [0] = "Invalid Farapayamak username or password",
        [-1] = "Access to this API is disabled",
        [-9] = "Sender line is not defined"
    };

    private readonly FarapayamakOptions _options;
    private readonly ILogger<FarapayamakSmsProvider> _logger;

    public FarapayamakSmsProvider(IOptions<FarapayamakOptions> options, ILogger<FarapayamakSmsProvider> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task<SmsResult> SendAsync(SmsMessage message, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Farapayamak provider invoked for {Mobile}", message.Mobile);

        if (string.IsNullOrWhiteSpace(_options.Username))
            return SmsResult.Fail("Farapayamak Username is not configured");
        if (string.IsNullOrWhiteSpace(_options.Password))
            return SmsResult.Fail("Farapayamak Password is not configured");
        if (string.IsNullOrWhiteSpace(message.Mobile))
            return SmsResult.Fail("Mobile is required");

        if (IsTemplateMode(message))
        {
            return await SendTemplateAsync(message, cancellationToken);
        }

        if (message.ScheduleAt.HasValue)
            return SmsResult.Fail("ScheduleAt requires template mode (TemplateId or TemplateParameters)");
        if (string.IsNullOrWhiteSpace(_options.From))
            return SmsResult.Fail("Farapayamak From is not configured for non-template send");
        if (string.IsNullOrWhiteSpace(message.Text))
            return SmsResult.Fail("Message is required");

        try
        {
            var client = new RestClient(_options.Username, _options.Password);
            var rawResponse = await Task.Run(() => client.SendSMS(message.Mobile, _options.From, message.Text), cancellationToken);
            var parsed = ParseResponse(rawResponse);

            if (parsed.IsSuccess)
            {
                _logger.LogInformation(
                    "Farapayamak send succeeded for {Mobile} with message id {MessageId} (status {Status}, rawType {RawType})",
                    message.Mobile,
                    parsed.MessageId ?? "n/a",
                    parsed.StatusCode?.ToString() ?? "n/a",
                    parsed.RawType ?? "unknown");

                return SmsResult.Ok(messageId: parsed.MessageId ?? string.Empty);
            }

            _logger.LogError(
                "Farapayamak send failed for {Mobile} with status {Status} ({Message}) rawType {RawType} rawValue {RawValue}",
                message.Mobile,
                parsed.StatusCode?.ToString() ?? "unknown",
                parsed.ErrorMessage ?? "Farapayamak send failed",
                parsed.RawType ?? "unknown",
                parsed.RawValue ?? "n/a");

            return SmsResult.Fail(parsed.ErrorMessage ?? "Farapayamak send failed", parsed.ErrorCode ?? parsed.StatusCode?.ToString());
        }
        catch (System.Exception ex)
        {
            _logger.LogError(ex, "Farapayamak send error for {Mobile}", message.Mobile);
            return SmsResult.Fail("Farapayamak error");
        }
    }

    private async Task<SmsResult> SendTemplateAsync(SmsMessage message, CancellationToken cancellationToken)
    {
        if (!TryBuildTemplatePayload(message, out var payloadText, out var bodyId, out var error))
        {
            return SmsResult.Fail(error ?? "Invalid template payload");
        }

        try
        {
            if (message.ScheduleAt.HasValue)
            {
                var scheduleDate = message.ScheduleAt.Value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                var rawResponse = await PostRestAsync(
                    BaseServiceNumberScheduleUrl,
                    new
                    {
                        username = _options.Username,
                        password = _options.Password,
                        text = payloadText,
                        to = message.Mobile,
                        bodyId,
                        scheduleDate
                    },
                    cancellationToken);

                return ParseRestApiResult(rawResponse, message.Mobile, "Farapayamak scheduled send failed");
            }

            var sendRawResponse = await PostRestAsync(
                BaseServiceNumberUrl,
                new
                {
                    username = _options.Username,
                    password = _options.Password,
                    text = payloadText,
                    to = message.Mobile,
                    bodyId
                },
                cancellationToken);

            return ParseRestApiResult(sendRawResponse, message.Mobile, "Farapayamak template send failed");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Farapayamak template send error for {Mobile}", message.Mobile);
            return SmsResult.Fail("Farapayamak template error");
        }
    }

    private static bool IsTemplateMode(SmsMessage message)
    {
        if (!string.IsNullOrWhiteSpace(message.TemplateId))
            return true;
        if (message.TemplateParameters is { Count: > 0 })
            return true;

        var text = message.Text?.Trim();
        return !string.IsNullOrWhiteSpace(text) && text.StartsWith("@@", StringComparison.Ordinal);
    }

    private static bool TryBuildTemplatePayload(
        SmsMessage message,
        out string payloadText,
        out int bodyId,
        out string? error)
    {
        payloadText = string.Empty;
        bodyId = 0;
        error = null;

        if (!string.IsNullOrWhiteSpace(message.TemplateId))
        {
            if (!int.TryParse(message.TemplateId, NumberStyles.Integer, CultureInfo.InvariantCulture, out bodyId))
            {
                error = "TemplateId must be a numeric bodyId for Farapayamak template send";
                return false;
            }

            if (message.TemplateParameters is { Count: > 0 })
            {
                payloadText = string.Join(';', message.TemplateParameters);
                return true;
            }

            if (!string.IsNullOrWhiteSpace(message.Text))
            {
                payloadText = message.Text.Trim();
                return true;
            }

            error = "Template send requires Text or TemplateParameters";
            return false;
        }

        if (TryParseMethod3Text(message.Text, out bodyId, out payloadText))
            return true;

        error = "Template mode requires TemplateId or method3 text format (@@bodyId...)";
        return false;
    }

    private static bool TryParseMethod3Text(string? text, out int bodyId, out string payloadText)
    {
        bodyId = 0;
        payloadText = string.Empty;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        var trimmed = text.Trim();
        if (!trimmed.StartsWith("@@", StringComparison.Ordinal))
            return false;

        var bodyIdText = string.Empty;
        var i = 2;
        while (i < trimmed.Length && char.IsDigit(trimmed[i]))
        {
            bodyIdText += trimmed[i];
            i++;
        }

        if (string.IsNullOrWhiteSpace(bodyIdText) || !int.TryParse(bodyIdText, NumberStyles.Integer, CultureInfo.InvariantCulture, out bodyId))
            return false;

        payloadText = i >= trimmed.Length ? string.Empty : trimmed[i..].TrimStart(';');
        return true;
    }

    private static async Task<string> PostRestAsync(string url, object payload, CancellationToken cancellationToken)
    {
        using var response = await HttpClient.PostAsJsonAsync(url, payload, cancellationToken);
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    private SmsResult ParseRestApiResult(string rawResponse, string mobile, string fallbackError)
    {
        var parsed = ParseResponse(rawResponse);
        if (parsed.IsSuccess)
        {
            _logger.LogInformation(
                "Farapayamak template send succeeded for {Mobile} with message id {MessageId} (status {Status})",
                mobile,
                parsed.MessageId ?? "n/a",
                parsed.StatusCode?.ToString() ?? "n/a");

            return SmsResult.Ok(parsed.MessageId ?? string.Empty);
        }

        _logger.LogError(
            "Farapayamak template send failed with status {Status}, code {Code}, error {Error}",
            parsed.StatusCode?.ToString() ?? "unknown",
            parsed.ErrorCode ?? "unknown",
            parsed.ErrorMessage ?? fallbackError);

        return SmsResult.Fail(parsed.ErrorMessage ?? fallbackError, parsed.ErrorCode ?? parsed.StatusCode?.ToString());
    }

    private static FarapayamakResponse ParseResponse(object? rawResponse)
    {
        var text = rawResponse?.ToString()?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(text))
        {
            return FarapayamakResponse.Fail(null, null, "Farapayamak empty response", rawResponse);
        }

        if (rawResponse is string rawString)
        {
            var jsonParsed = ParseJsonResponse(rawString, rawResponse);
            if (jsonParsed is not null)
                return jsonParsed;

            return ParseTextResponse(rawString, rawResponse);
        }

        var rawType = rawResponse?.GetType();
        if (rawType?.FullName == "Farapayamak.RestResponse")
        {
            var statusValue = GetPropertyValue(rawResponse, "RetStatus");
            var statusString = statusValue?.ToString();
            long? statusCode = long.TryParse(statusString, out var s) ? s : null;

            var value = GetPropertyValue(rawResponse, "Value")?.ToString() ?? string.Empty;
            var statusDescription = GetPropertyValue(rawResponse, "StrRetStatus")?.ToString();

            if (statusCode == 1 && !string.IsNullOrWhiteSpace(value))
            {
                if (TryInterpretErrorCode(value, out var detectedErrorCode))
                {
                    var detectedErrorMessage = ResolveErrorMessage(detectedErrorCode, statusDescription);
                    return FarapayamakResponse.Fail(
                        statusCode,
                        detectedErrorCode.ToString(CultureInfo.InvariantCulture),
                        detectedErrorMessage,
                        rawResponse);
                }

                var messageId = ExtractMessageId(value);
                return FarapayamakResponse.Ok(messageId, statusCode, rawResponse);
            }

            var providerCode = TryParseCode(value) ?? statusCode;
            var error = ResolveErrorMessage(providerCode, statusDescription);

            return FarapayamakResponse.Fail(statusCode, providerCode?.ToString(), error, rawResponse);
        }

        return ParseTextResponse(text, rawResponse);
    }

    private static FarapayamakResponse? ParseJsonResponse(string text, object? rawResponse)
    {
        try
        {
            var json = JsonSerializer.Deserialize<FarapayamakJsonResponse>(text, JsonOptions);
            if (json is null)
                return null;

            var statusCode = json.RetStatus;
            var value = json.Value?.Trim();
            var statusDescription = json.StrRetStatus?.Trim();

            if (statusCode == 1 && !string.IsNullOrWhiteSpace(value))
            {
                if (TryInterpretErrorCode(value, out var detectedErrorCode))
                {
                    var detectedErrorMessage = ResolveErrorMessage(detectedErrorCode, statusDescription);
                    return FarapayamakResponse.Fail(
                        statusCode,
                        detectedErrorCode.ToString(CultureInfo.InvariantCulture),
                        detectedErrorMessage,
                        rawResponse);
                }

                var messageId = ExtractMessageId(value);
                return FarapayamakResponse.Ok(messageId, statusCode, rawResponse);
            }

            var providerCode = TryParseCode(value) ?? statusCode;
            var error = ResolveErrorMessage(providerCode, statusDescription);
            return FarapayamakResponse.Fail(statusCode, providerCode?.ToString(), error, rawResponse);
        }
        catch
        {
            return null;
        }
    }

    private static FarapayamakResponse ParseTextResponse(string text, object? rawResponse)
    {
        var tokens = text.Split(new[] { ',', '#', ';', '\n', '\r', ' ' }, StringSplitOptions.RemoveEmptyEntries);

        if (tokens.Length == 0)
        {
            return FarapayamakResponse.Fail(null, null, "Farapayamak invalid response", rawResponse);
        }

        if (!long.TryParse(tokens[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var firstTokenCode))
        {
            // Some APIs return only message id without status when success.
            if (tokens.Length == 1 && IsSuccessReference(tokens[0], 5))
            {
                return FarapayamakResponse.Ok(tokens[0], 0, rawResponse);
            }

            return FarapayamakResponse.Fail(null, null, "Farapayamak unexpected response", rawResponse);
        }

        if (tokens.Length == 1 && IsSuccessReference(tokens[0], 5))
        {
            return FarapayamakResponse.Ok(tokens[0], 1, rawResponse);
        }

        if (firstTokenCode == 1 && tokens.Length > 1 && IsDigitsOnly(tokens[1]))
        {
            return FarapayamakResponse.Ok(tokens[1], firstTokenCode, rawResponse);
        }

        var errorMessage = ResolveErrorMessage(firstTokenCode, null);
        return FarapayamakResponse.Fail(firstTokenCode, firstTokenCode.ToString(CultureInfo.InvariantCulture), errorMessage, rawResponse);
    }

    private static bool IsSuccessReference(string value, int minimumDigits)
    {
        return IsDigitsOnly(value) && value.Length >= minimumDigits;
    }

    private static long? TryParseCode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var code) ? code : null;
    }

    // Some Farapayamak APIs return RetStatus=1 with Value=<error-code> (e.g., 18 => invalid mobile).
    // Treat short known error codes as failures, not as message ids.
    private static bool TryInterpretErrorCode(string value, out long providerCode)
    {
        providerCode = 0;
        if (!long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            return false;

        if (IsSuccessReference(value, 5))
            return false;

        if (!ErrorCodeMessages.ContainsKey(parsed))
            return false;

        providerCode = parsed;
        return true;
    }

    private static string ResolveErrorMessage(long? code, string? fallback)
    {
        if (code is not null && ErrorCodeMessages.TryGetValue(code.Value, out var mapped))
            return mapped;

        if (!string.IsNullOrWhiteSpace(fallback))
            return fallback;

        return code is null
            ? "Farapayamak returned an unknown response"
            : $"Farapayamak returned status {code.Value.ToString(CultureInfo.InvariantCulture)}";
    }

    private static bool IsDigitsOnly(string value)
    {
        for (var i = 0; i < value.Length; i++)
        {
            if (!char.IsDigit(value[i]))
            {
                return false;
            }
        }

        return value.Length > 0;
    }

    private static string? ExtractMessageId(string value)
    {
        var tokens = value.Split(new[] { ',', '#', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var token in tokens)
        {
            if (IsDigitsOnly(token))
            {
                return token;
            }
        }

        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static object? GetPropertyValue(object? target, string propertyName)
    {
        if (target is null)
        {
            return null;
        }

        var prop = target.GetType().GetProperty(propertyName);
        return prop?.GetValue(target);
    }

    private sealed record FarapayamakResponse(
        bool IsSuccess,
        string? MessageId,
        long? StatusCode,
        string? ErrorCode,
        string? ErrorMessage,
        string? RawType,
        string? RawValue)
    {
        public static FarapayamakResponse Ok(string? messageId, long? statusCode, object? raw) =>
            new(true, messageId, statusCode, null, null, raw?.GetType().FullName, raw?.ToString());

        public static FarapayamakResponse Fail(long? statusCode, string? errorCode, string error, object? raw) =>
            new(false, null, statusCode, errorCode, error, raw?.GetType().FullName, raw?.ToString());
    }

    private sealed class FarapayamakJsonResponse
    {
        public string? Value { get; set; }
        public long? RetStatus { get; set; }
        public string? StrRetStatus { get; set; }
    }
}
