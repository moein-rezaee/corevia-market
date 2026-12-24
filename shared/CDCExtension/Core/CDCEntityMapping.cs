namespace CDCExtension.Core;

/// <summary>
/// Mapping configuration for a CDC-enabled entity.
/// </summary>
public sealed class CDCEntityMapping
{
	/// <summary>
	/// The entity type name (e.g., "Item", "Party").
	/// </summary>
	public required string EntityType { get; init; }

	/// <summary>
	/// The database schema (e.g., "INV", "GNR", "SLS").
	/// </summary>
	public required string Schema { get; init; }

	/// <summary>
	/// The table name.
	/// </summary>
	public required string Table { get; init; }

	/// <summary>
	/// The CDC capture instance name.
	/// </summary>
	public required string CaptureInstance { get; init; }

	/// <summary>
	/// The primary key column name.
	/// </summary>
	public required string PrimaryKey { get; init; }
}

/// <summary>
/// Registry for CDC entity mappings.
/// </summary>
public sealed class CDCEntityMappingRegistry
{
	private readonly Dictionary<string, CDCEntityMapping> _mappings = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// Register an entity mapping.
	/// </summary>
	public CDCEntityMappingRegistry Register(CDCEntityMapping mapping)
	{
		_mappings[mapping.EntityType] = mapping;
		return this;
	}

	/// <summary>
	/// Register multiple entity mappings.
	/// </summary>
	public CDCEntityMappingRegistry RegisterRange(IEnumerable<CDCEntityMapping> mappings)
	{
		foreach (var mapping in mappings)
		{
			_mappings[mapping.EntityType] = mapping;
		}
		return this;
	}

	/// <summary>
	/// Get mapping for an entity type.
	/// </summary>
	public CDCEntityMapping? GetMapping(string entityType)
	{
		return _mappings.TryGetValue(entityType, out var mapping) ? mapping : null;
	}

	/// <summary>
	/// Get all registered mappings.
	/// </summary>
	public IReadOnlyCollection<CDCEntityMapping> GetAllMappings() => [.. _mappings.Values];

	/// <summary>
	/// Get all registered entity types.
	/// </summary>
	public IReadOnlyCollection<string> GetEntityTypes() => [.. _mappings.Keys];
}
