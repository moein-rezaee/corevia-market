namespace ConfigLoaderExtension;

public static class RuntimeEnvironmentFileLoader
{
    public static void Load()
    {
        var currentDirectoryEnvPath = Path.Combine(Directory.GetCurrentDirectory(), ".env");
        if (File.Exists(currentDirectoryEnvPath))
        {
            LoadFile(currentDirectoryEnvPath);
        }

        var baseDirectoryEnvPath = Path.Combine(AppContext.BaseDirectory, ".env");
        if (!PathsEqual(baseDirectoryEnvPath, currentDirectoryEnvPath) && File.Exists(baseDirectoryEnvPath))
        {
            LoadFile(baseDirectoryEnvPath);
        }
    }

    private static void LoadFile(string path)
    {
        foreach (var rawLine in File.ReadLines(path))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            if (line.StartsWith("export ", StringComparison.Ordinal))
            {
                line = line["export ".Length..].TrimStart();
            }

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
            {
                continue;
            }

            var key = line[..separatorIndex].Trim();
            var value = line[(separatorIndex + 1)..].Trim();
            if (key.Length == 0)
            {
                continue;
            }

            var unquotedValue = Unquote(value);
            if (string.IsNullOrWhiteSpace(unquotedValue))
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key)))
            {
                Environment.SetEnvironmentVariable(key, unquotedValue);
            }
        }
    }

    private static string Unquote(string value)
    {
        if (value.Length >= 2 &&
            ((value[0] == '"' && value[^1] == '"') ||
             (value[0] == '\'' && value[^1] == '\'')))
        {
            return value[1..^1];
        }

        return value;
    }

    private static bool PathsEqual(string first, string second)
    {
        return string.Equals(
            Path.GetFullPath(first),
            Path.GetFullPath(second),
            OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal);
    }
}
