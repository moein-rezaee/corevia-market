namespace CDCExtension.Core;

/// <summary>
/// Represents a single CDC change record.
/// </summary>
public class CDCChange
{
	/// <summary>
	/// The Log Sequence Number for this change.
	/// </summary>
	public byte[] LSN { get; set; } = [];

	/// <summary>
	/// The sequence value within the LSN.
	/// </summary>
	public byte[] SeqVal { get; set; } = [];

	/// <summary>
	/// Operation type: 1=Delete, 2=Insert, 3=Before Update, 4=After Update
	/// </summary>
	public int Operation { get; set; }

	/// <summary>
	/// Primary key value of the changed record.
	/// </summary>
	public long PrimaryKeyValue { get; set; }

	/// <summary>
	/// Entity type name (e.g., "Item", "Party", "Quotation").
	/// </summary>
	public string EntityType { get; set; } = string.Empty;

	/// <summary>
	/// Schema name (e.g., "INV", "GNR", "SLS").
	/// </summary>
	public string Schema { get; set; } = string.Empty;

	/// <summary>
	/// Table name.
	/// </summary>
	public string Table { get; set; } = string.Empty;

	/// <summary>
	/// Timestamp when the change was committed.
	/// </summary>
	public DateTime CommitTime { get; set; }

	/// <summary>
	/// Raw data from the CDC table as dictionary.
	/// </summary>
	public Dictionary<string, object?> Data { get; set; } = [];

	/// <summary>
	/// Get operation type as enum.
	/// </summary>
	public CDCOperationType OperationType => Operation switch
	{
		1 => CDCOperationType.Delete,
		2 => CDCOperationType.Insert,
		3 => CDCOperationType.BeforeUpdate,
		4 => CDCOperationType.AfterUpdate,
		_ => CDCOperationType.Unknown
	};
}

/// <summary>
/// CDC operation types.
/// </summary>
public enum CDCOperationType
{
	Unknown = 0,
	Delete = 1,
	Insert = 2,
	BeforeUpdate = 3,
	AfterUpdate = 4
}
