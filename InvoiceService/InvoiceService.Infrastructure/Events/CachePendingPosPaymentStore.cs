using CacheExtension.Abstractions;
using InvoiceService.Domain.Clients;
using InvoiceService.Domain.Ports;

namespace InvoiceService.Infrastructure.Events;

internal sealed class CachePendingPosPaymentStore(ICacheService cache) : IPendingPosPaymentStore
{
	private readonly ICacheService _cache = cache;

	public async Task<PendingPosInvoicePayment?> GetByRequestIdAsync(
	    string requestId,
	    CancellationToken cancellationToken = default)
	{
		if (string.IsNullOrWhiteSpace(requestId))
		{
			return null;
		}

		var callbackToken = await _cache
		    .GetAsync<string>(RequestKey(requestId), cancellationToken)
		    .ConfigureAwait(false);

		return string.IsNullOrWhiteSpace(callbackToken)
		    ? null
		    : await GetByCallbackTokenAsync(callbackToken, cancellationToken).ConfigureAwait(false);
	}

	public Task<PendingPosInvoicePayment?> GetByCallbackTokenAsync(
	    string callbackToken,
	    CancellationToken cancellationToken = default)
	{
		return string.IsNullOrWhiteSpace(callbackToken)
		    ? Task.FromResult<PendingPosInvoicePayment?>(null)
		    : _cache.GetAsync<PendingPosInvoicePayment>(CallbackKey(callbackToken), cancellationToken);
	}

	public Task SavePendingAsync(
	    PendingPosInvoicePayment payment,
	    TimeSpan ttl,
	    CancellationToken cancellationToken = default)
	{
		return Task.WhenAll(
		    _cache.SetAsync(CallbackKey(payment.CallbackToken), payment, ttl, cancellationToken),
		    _cache.SetAsync(RequestKey(payment.RequestId), payment.CallbackToken, ttl, cancellationToken));
	}

	public Task MarkCompletedAsync(
	    PendingPosInvoicePayment payment,
	    TimeSpan ttl,
	    CancellationToken cancellationToken = default)
	{
		var completed = payment with { Completed = true };
		return Task.WhenAll(
		    _cache.SetAsync(CallbackKey(completed.CallbackToken), completed, ttl, cancellationToken),
		    _cache.SetAsync(RequestKey(completed.RequestId), completed.CallbackToken, ttl, cancellationToken));
	}

	public Task RemoveAsync(
	    PendingPosInvoicePayment payment,
	    CancellationToken cancellationToken = default)
	{
		return Task.WhenAll(
		    _cache.RemoveAsync(CallbackKey(payment.CallbackToken), cancellationToken),
		    _cache.RemoveAsync(RequestKey(payment.RequestId), cancellationToken));
	}

	private static string CallbackKey(string callbackToken)
	    => $"invoice:pos-payment:callback:{callbackToken}";

	private static string RequestKey(string requestId)
	    => $"invoice:pos-payment:request:{requestId}";
}
