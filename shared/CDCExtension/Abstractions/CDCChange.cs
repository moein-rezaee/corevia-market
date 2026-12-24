namespace CDCExtension.Abstractions;

/// <summary>
/// Represents a single change captured by CDC.
/// </summary>
public sealed class CDCChange
{
	/// <summary>
	/// The type of entity that changed (e.g., "Item", "Party", "Quotation").
	/// </summary>
	public required string EntityType { get; init; }

	/// <summary>
	/// The primary key value of the changed entity.
	/// </summary>
	public required long EntityId { get; init; }

	/// <summary>
	/// The type of change operation.
	/// </summary>
	public required CDCOperation Operation { get; init; }

	/// <summary>
	/// The LSN (Log Sequence Number) of this change.
	/// </summary>
	public required byte[] Lsn { get; init; }

	/// <summary>
	/// When the change was captured.
	/// </summary>
	public required DateTimeOffset CapturedAt { get; init; }

	/// <summary>
	/// The raw column data from the CDC table.
	/// Key = column name, Value = column value.
	/// </summary>
	public Dictionary<string, object?> Data { get; init; } = [];
}

/// <summary>
/// CDC operation type.
/// </summary>
public enum CDCOperation
{
	/// <summary>Insert operation.</summary>
	Insert = 1,

	/// <summary>Update (before image).</summary>
	UpdateBefore = 2,

	/// <summary>Update (after image).</summary>
	UpdateAfter = 3,

	/// <summary>Delete operation.</summary>
	Delete = 4
}
