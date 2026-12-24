using OrderService.Domain.Options;

namespace OrderService.Infrastructure.SepidarDB.Helpers;

internal static class QuotationCommissionBrokerPolicy
{
	public static bool ShouldWrite(
		QuotationCommissionBrokerOptions options,
		string? description,
		string? gatewayMarkerKey) =>
		options.Enabled && (!options.RequireWooGatewayMarker || HasWooGatewayMarker(description, gatewayMarkerKey));

	public static bool HasWooGatewayMarker(string? description, string? gatewayMarkerKey)
	{
		if (string.IsNullOrWhiteSpace(description) || string.IsNullOrWhiteSpace(gatewayMarkerKey))
		{
			return false;
		}

		var marker = $"{gatewayMarkerKey.Trim()}:";
		var searchFrom = 0;
		while (searchFrom < description.Length)
		{
			var markerIndex = description.IndexOf(marker, searchFrom, StringComparison.OrdinalIgnoreCase);
			if (markerIndex < 0)
			{
				return false;
			}

			var hasTokenBoundary = markerIndex == 0 ||
				char.IsWhiteSpace(description[markerIndex - 1]) ||
				description[markerIndex - 1] is '*' or '|' or ';' or '؛' or ',' or '،';
			var valueIndex = markerIndex + marker.Length;
			var hasGatewayValue = valueIndex < description.Length &&
				!char.IsWhiteSpace(description[valueIndex]) &&
				description[valueIndex] is not '*' and not '|';

			if (hasTokenBoundary && hasGatewayValue)
			{
				return true;
			}

			searchFrom = markerIndex + 1;
		}

		return false;
	}
}
