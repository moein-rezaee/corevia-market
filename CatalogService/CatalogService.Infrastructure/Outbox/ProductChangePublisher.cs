using CatalogService.Contracts.Events;
using EventBus.Abstractions;

namespace CatalogService.Infrastructure.Outbox;

/// <summary>How a Change Tracking handler announces that products changed.</summary>
internal interface IProductChangePublisher
{
	/// <summary>
	/// Announces the changed products. Throws when the announcement could not be made durable, so the Change
	/// Tracking position is not moved past changes that were not recorded.
	/// </summary>
	Task PublishChangedAsync(IEnumerable<string> productCodes, CancellationToken cancellationToken);
}

/// <summary>
/// With the outbox enabled (customer setting <c>CT:Outbox:Enabled</c>) the announcement is written to the durable
/// CoreviaShared outbox and delivered by <see cref="ProductChangeOutboxPublisherHostedService"/>; without it the
/// event is published to the broker directly, as before.
/// </summary>
internal sealed class ProductChangePublisher(ProductChangeOutbox outbox, IEventBus eventBus) : IProductChangePublisher
{
	public async Task PublishChangedAsync(IEnumerable<string> productCodes, CancellationToken cancellationToken)
	{
		var codes = productCodes.Where(code => !string.IsNullOrWhiteSpace(code)).Select(code => code.Trim()).Distinct(StringComparer.Ordinal).ToArray();
		if (codes.Length == 0) return;

		if (outbox.Enabled)
		{
			await outbox.EnqueueAsync(codes, ProductChangeOutbox.ChangedKind, cancellationToken).ConfigureAwait(false);
			return;
		}

		foreach (var code in codes)
			await eventBus.PublishAsync(new CatalogProductChangedIntegrationEvent { ProductCode = code }, cancellationToken).ConfigureAwait(false);
	}
}
