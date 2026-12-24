namespace CDCExtension.Core;

/// <summary>
/// Mapping configuration for a CDC-tracked table.
/// </summary>
public class CDCTableMapping
{
	/// <summary>
	/// Entity type name used in events (e.g., "Item", "Party").
	/// </summary>
	public string EntityType { get; set; } = string.Empty;

	/// <summary>
	/// Database schema (e.g., "INV", "GNR", "SLS").
	/// </summary>
	public string Schema { get; set; } = string.Empty;

	/// <summary>
	/// Table name.
	/// </summary>
	public string Table { get; set; } = string.Empty;

	/// <summary>
	/// CDC capture instance name (usually Schema_Table).
	/// </summary>
	public string CaptureInstance { get; set; } = string.Empty;

	/// <summary>
	/// Primary key column name.
	/// </summary>
	public string PrimaryKey { get; set; } = string.Empty;

	/// <summary>
	/// Whether this table is enabled for CDC polling.
	/// </summary>
	public bool Enabled { get; set; } = true;

	public CDCTableMapping() { }

	public CDCTableMapping(string entityType, string schema, string table, string primaryKey)
	{
		EntityType = entityType;
		Schema = schema;
		Table = table;
		CaptureInstance = $"{schema}_{table}";
		PrimaryKey = primaryKey;
	}
}
