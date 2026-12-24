using System.Net.Http.Json;
using System.Security.Cryptography;
using ErrorHandling.Core.Exceptions;
using InvoiceService.Domain.Clients;
using InvoiceService.Domain.Ports;
using InvoiceService.Infrastructure.Events;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace InvoiceService.Infrastructure.ServiceClients;

internal sealed class PosServiceClient(
    HttpClient httpClient,
    IConfiguration configuration,
    IPendingPosPaymentStore pendingStore,
    IOptions<ServiceClientsOptions> options,
    IOptions<PosPaymentCallbackOptions> callbackOptions,
    ILogger<PosServiceClient> logger) : IPosServiceClient
{
	private static readonly SemaphoreSlim PosStartGate = new(1, 1);
	private readonly HttpClient _httpClient = httpClient;
	private readonly IConfiguration _configuration = configuration;
	private readonly IPendingPosPaymentStore _pendingStore = pendingStore;
	private readonly ServiceClientsOptions _options = options.Value;
	private readonly PosPaymentCallbackOptions _callbackOptions = callbackOptions.Value;
	private readonly ILogger<PosServiceClient> _logger = logger;

	public async Task<PosInvoicePaymentStartResult> StartInvoicePaymentAsync(
	    PosInvoicePaymentRequest request,
	    CancellationToken cancellationToken = default)
	{
		// Get + save must be serialized. Without this gate two concurrent
		// deliveries of the same approval event can both observe an empty cache
		// and each start a physical terminal transaction.
		await PosStartGate.WaitAsync(cancellationToken).ConfigureAwait(false);
		PendingPosInvoicePayment? pending = null;
		try
		{
			var existing = await _pendingStore
			    .GetByRequestIdAsync(request.RequestId, cancellationToken)
			    .ConfigureAwait(false);
			if (existing is not null)
			{
				_logger.LogInformation(
				    "POS payment start skipped because a pending/completed callback record already exists. InvoiceId={InvoiceId}, RequestId={RequestId}, Completed={Completed}",
				    request.InvoiceId,
				    request.RequestId,
				    existing.Completed);
				return new PosInvoicePaymentStartResult(true, request.RequestId, "POS payment callback already registered.");
			}

		pending = new PendingPosInvoicePayment(
		    CreateCallbackToken(),
		    request.RequestId,
		    request.InvoiceId,
		    request.InvoiceNumber,
		    request.Amount,
		    DateTime.UtcNow);
		var pendingTtl = TimeSpan.FromMinutes(_callbackOptions.PendingTtlMinutes <= 0 ? 30 : _callbackOptions.PendingTtlMinutes);

		await _pendingStore
		    .SavePendingAsync(pending, pendingTtl, cancellationToken)
		    .ConfigureAwait(false);

			var callbackUrl = BuildCallbackUrl(pending.CallbackToken);
			var posRequest = new PosPurchaseCallbackRequest(
				request.RequestId,
				ToRialAmount(request.Amount),
				callbackUrl,
				request.PosDeviceCode);

			await SendStartRequestWithTransportRetryAsync(posRequest, request, cancellationToken)
			    .ConfigureAwait(false);

			_logger.LogInformation(
			    "POS callback payment start requested. InvoiceId={InvoiceId}, RequestId={RequestId}",
			    request.InvoiceId,
			    request.RequestId);

			return new PosInvoicePaymentStartResult(true, request.RequestId, "POS callback payment registered.");
		}
		catch (HttpRequestException ex)
		{
			if (pending is not null)
			{
				await MarkCompletedAsync(pending, cancellationToken).ConfigureAwait(false);
			}
			_logger.LogError(ex, "Failed to start POS payment for invoice {InvoiceId}", request.InvoiceId);
			throw new ExternalServiceException($"Failed to start POS payment for invoice '{request.InvoiceId}'.", innerException: ex);
		}
		catch (Exception ex) when (ex is not ExternalServiceException)
		{
			if (pending is not null)
			{
				await MarkCompletedAsync(pending, cancellationToken).ConfigureAwait(false);
			}
			_logger.LogError(ex, "Unexpected error while starting POS payment for invoice {InvoiceId}", request.InvoiceId);
			throw;
		}
		finally
		{
			PosStartGate.Release();
		}
	}

	private async Task SendStartRequestWithTransportRetryAsync(
	    PosPurchaseCallbackRequest posRequest,
	    PosInvoicePaymentRequest request,
	    CancellationToken cancellationToken)
	{
		var attemptCount = Math.Max(_callbackOptions.StartRetryCount, 1);
		var delay = TimeSpan.FromSeconds(Math.Max(_callbackOptions.StartRetryDelaySeconds, 0));

		for (var attempt = 1; ; attempt++)
		{
			try
			{
				using var response = await _httpClient
				    .PostAsJsonAsync(_options.PosStartPaymentPath, posRequest, cancellationToken)
				    .ConfigureAwait(false);

				if (response.IsSuccessStatusCode)
				{
					return;
				}

				throw new InvalidOperationException(
				    $"POS payment start returned HTTP {(int)response.StatusCode} after reaching POS; no retry will be attempted for invoice '{request.InvoiceId}'.");
			}
			catch (Exception ex) when (
			    (ex is HttpRequestException || ex is TaskCanceledException) &&
			    !cancellationToken.IsCancellationRequested &&
			    attempt < attemptCount)
			{
				_logger.LogWarning(
				    "POS payment start transport failed; retrying. InvoiceId={InvoiceId}, RequestId={RequestId}, Attempt={Attempt}",
				    request.InvoiceId,
				    request.RequestId,
				    attempt);
			}

			if (attempt >= attemptCount)
			{
				throw new HttpRequestException(
				    $"POS payment start failed after {attemptCount} transport attempts for invoice '{request.InvoiceId}'.");
			}

			if (delay > TimeSpan.Zero)
			{
				await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
			}
		}
	}

	private async Task MarkCompletedAsync(
	    PendingPosInvoicePayment pending,
	    CancellationToken cancellationToken)
	{
		var ttl = TimeSpan.FromMinutes(_callbackOptions.CompletedTtlMinutes <= 0 ? 1440 : _callbackOptions.CompletedTtlMinutes);
		await _pendingStore.MarkCompletedAsync(pending, ttl, cancellationToken).ConfigureAwait(false);
	}

	private string BuildCallbackUrl(string callbackToken)
	{
		var baseUrl = _configuration["INVOICE_BASE_URL"];
		if (string.IsNullOrWhiteSpace(baseUrl))
		{
			throw new InvalidOperationException("INVOICE_BASE_URL must be configured so POS can call the InvoiceService POS payment callback adapter.");
		}

		return $"{baseUrl.TrimEnd('/')}/v1/api/PosPaymentWebhook/Callback/{Uri.EscapeDataString(callbackToken)}";
	}

	private static long ToRialAmount(decimal amount)
	{
		if (amount <= 0)
		{
			throw new BadRequestException("POS payment amount must be positive.", "PosPaymentAmountRequired");
		}

		var rounded = decimal.Round(amount, 0, MidpointRounding.AwayFromZero);
		if (rounded != amount || rounded > long.MaxValue)
		{
			throw new BadRequestException("POS payment amount must be a whole rial amount.", "InvalidPosPaymentAmount");
		}

		return decimal.ToInt64(rounded);
	}

	private static string CreateCallbackToken()
	{
		var bytes = RandomNumberGenerator.GetBytes(32);
		return Convert.ToBase64String(bytes)
		    .TrimEnd('=')
		    .Replace('+', '-')
		    .Replace('/', '_');
	}

	private sealed record PosPurchaseCallbackRequest(
		string RequestId,
		long AmountInRials,
		string CallbackUrl,
		string DeviceCode);
}
