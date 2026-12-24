namespace CustomerService.Infrastructure.SepidarDB.Helpers;

/// <summary>
/// Sepidar stores Arabic letter forms (U+064A yeh, U+0643 kaf) in every name and title, so its search box only
/// finds text written the same way. Text coming from a web shop uses the Persian forms (U+06CC, U+06A9);
/// it is converted before it is stored or used to look a record up.
/// </summary>
internal static class SepidarText
{
	public static string? ToSepidar(string? value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return value;
		}

		var chars = value.Trim().ToCharArray();
		for (var index = 0; index < chars.Length; index++)
		{
			chars[index] = chars[index] switch
			{
				'\u06CC' or '\u0649' => '\u064A',
				'\u06A9' => '\u0643',
				_ => chars[index]
			};
		}

		return string.Join(' ', new string(chars).Split(' ', StringSplitOptions.RemoveEmptyEntries));
	}

	public static string ToSepidarOrEmpty(string? value) => ToSepidar(value) ?? string.Empty;
}
