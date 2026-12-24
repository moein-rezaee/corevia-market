namespace CDCExtension.Abstractions;

/// <summary>
/// Handler for CDC changes. Implement this to process changes for specific entity types.
/// </summary>
public interface ICDCChangeHandler
{
	/// <summary>
	/// The entity type this handler processes (e.g., "Item", "Party", "Quotation").
	/// </summary>
	string EntityType { get; }

	/// <summary>
	/// Handle a batch of CDC changes and publish relevant events.
	/// </summary>
	/// <param name="changes">The CDC changes to process.</param>
	/// <param name="cancellationToken">Cancellation token.</param>
	/// <returns>Number of successfully processed changes.</returns>
	Task<int> HandleChangesAsync(IReadOnlyCollection<CDCChange> changes, CancellationToken cancellationToken = default);
}
