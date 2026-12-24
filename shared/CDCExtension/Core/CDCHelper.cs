using CDCExtension.Abstractions;
using CDCExtension.Core;

namespace CDCExtension.Core;

/// <summary>
/// Utility helper methods for CDC operations.
/// </summary>
public static class CDCHelper
{
	/// <summary>
	/// Get list of enabled entity types based on registry and options entity type filters.
	/// </summary>
	public static List<string> GetEnabledEntityTypesByRegistry(
	    CDCEntityMappingRegistry registry,
	    CDCOptions options)
	{
		return [.. registry.GetEntityTypes().Where(et => options.EntityTypes.GetValueOrDefault(et, true))];
	}
}
