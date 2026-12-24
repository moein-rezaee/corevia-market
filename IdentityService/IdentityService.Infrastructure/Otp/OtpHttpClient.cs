using System;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using IdentityService.Domain.Interfaces;
using ErrorHandling.Core.Exceptions;

namespace IdentityService.Infrastructure.Otp;

public class OtpHttpClient : IOtpClient
{
    private readonly HttpClient _http;

    public OtpHttpClient(HttpClient http)
    {
        _http = http;
    }

    public async Task SendCodeAsync(string phoneNumber, CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = new { PhoneNumber = phoneNumber };
            using var response = await _http.PostAsJsonAsync("v1/api/Otp/Send", payload, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    var (message, errorCode) = await ReadProblemAsync(response, cancellationToken);
                    throw new BadRequestException(message, errorCode);
                }

                throw new ExternalServiceException("Failed to send verification code.", response.StatusCode);
            }
        }
        catch (HttpRequestException ex)
        {
            throw new ExternalServiceException("OTP service is unavailable.", ex.StatusCode ?? HttpStatusCode.BadGateway, innerException: ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ExternalServiceException("OTP service request timed out.", HttpStatusCode.GatewayTimeout, innerException: ex);
        }
    }

    public async Task<bool> VerifyCodeAsync(string phoneNumber, string code, CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = new { PhoneNumber = phoneNumber, Code = code };
            using var response = await _http.PostAsJsonAsync("v1/api/Otp/Verify", payload, cancellationToken);
            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                return false;
            }

            if (!response.IsSuccessStatusCode)
            {
                throw new ExternalServiceException("Failed to verify code with OTP service.", response.StatusCode);
            }

            var success = await response.Content.ReadFromJsonAsync<bool>(cancellationToken: cancellationToken);
            return success;
        }
        catch (HttpRequestException ex)
        {
            throw new ExternalServiceException("OTP service is unavailable.", ex.StatusCode ?? HttpStatusCode.BadGateway, innerException: ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ExternalServiceException("OTP service request timed out.", HttpStatusCode.GatewayTimeout, innerException: ex);
        }
    }

    private static async Task<(string Message, string ErrorCode)> ReadProblemAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var fallbackMessage = "ارسال کد تایید برای این شماره امکان‌پذیر نیست.";
        var fallbackErrorCode = "otp_send_bad_request";

        try
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(body))
            {
                return (fallbackMessage, fallbackErrorCode);
            }

            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;

            var detail = root.TryGetProperty("detail", out var d) ? d.GetString() : null;
            var title = root.TryGetProperty("title", out var t) ? t.GetString() : null;
            var message = !string.IsNullOrWhiteSpace(detail) ? detail : (!string.IsNullOrWhiteSpace(title) ? title : fallbackMessage);

            var errorCode = root.TryGetProperty("errorCode", out var ec) ? ec.GetString() : null;
            return (message ?? fallbackMessage, errorCode ?? fallbackErrorCode);
        }
        catch
        {
            return (fallbackMessage, fallbackErrorCode);
        }
    }
}
