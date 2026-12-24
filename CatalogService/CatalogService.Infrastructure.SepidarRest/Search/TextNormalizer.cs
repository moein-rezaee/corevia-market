using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CatalogService.Infrastructure.SepidarRest.Search;

public static class TextNormalizer
{
    private static readonly Dictionary<char, char> CharacterReplacements = new()
    {
        ['ي'] = 'ی',
        ['ى'] = 'ی',
        ['ی'] = 'ی',
        ['ك'] = 'ک',
        ['ک'] = 'ک',
        ['ؤ'] = 'و',
        ['ئ'] = 'ی',
        ['أ'] = 'ا',
        ['إ'] = 'ا',
        ['آ'] = 'ا'
    };

    public static string Normalize(string? input, bool preserveSpaces = true)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(input.Length);
        foreach (var rune in input.Normalize(NormalizationForm.FormKC))
        {
            var ch = char.ToLowerInvariant(rune);
            if (TryMapDigit(ch, out var digit))
            {
                builder.Append(digit);
                continue;
            }

            if (CharacterReplacements.TryGetValue(ch, out var replacement))
            {
                builder.Append(replacement);
                continue;
            }

            if (char.IsLetterOrDigit(ch))
            {
                builder.Append(ch);
                continue;
            }

            if (preserveSpaces && char.IsWhiteSpace(ch))
            {
                if (builder.Length == 0 || builder[^1] == ' ')
                {
                    continue;
                }

                builder.Append(' ');
            }
        }

        return preserveSpaces
            ? builder.ToString().Trim()
            : builder.ToString();
    }

    public static string NormalizeCompact(string? input)
    {
        return Normalize(input, preserveSpaces: false).Replace(" ", string.Empty, StringComparison.Ordinal);
    }

    public static IReadOnlyCollection<string> Tokenize(string? input)
    {
        var normalized = Normalize(input);
        if (string.IsNullOrEmpty(normalized))
        {
            return Array.Empty<string>();
        }

        return normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    private static bool TryMapDigit(char ch, out char digit)
    {
        if (ch is >= '0' and <= '9')
        {
            digit = ch;
            return true;
        }

        // Persian digits
        if (ch is >= '۰' and <= '۹')
        {
            digit = (char)('0' + (ch - '۰'));
            return true;
        }

        // Arabic indic digits
        if (ch is >= '٠' and <= '٩')
        {
            digit = (char)('0' + (ch - '٠'));
            return true;
        }

        digit = default;
        return false;
    }
}
