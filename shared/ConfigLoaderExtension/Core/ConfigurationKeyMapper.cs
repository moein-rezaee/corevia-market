using ConfigLoaderExtension.Abstractions;

namespace ConfigLoaderExtension.Core;

public class ConfigurationKeyMapper : IConfigurationKeyMapper
{
    public string ToDotNetConfigurationKey(string key)
    {
        var segments = key.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var converted = segments.Select(ConvertSegment);
        return string.Join(':', converted);
    }

    private static string ConvertSegment(string segment)
    {
        if (int.TryParse(segment, out _))
        {
            return segment;
        }

        var parts = segment.Split('-', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
        {
            return segment;
        }

        return string.Concat(parts.Select(ToPascalCase));
    }

    private static string ToPascalCase(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        if (value.Length == 1)
        {
            return value.ToUpperInvariant();
        }

        return char.ToUpperInvariant(value[0]) + value[1..];
    }
}
