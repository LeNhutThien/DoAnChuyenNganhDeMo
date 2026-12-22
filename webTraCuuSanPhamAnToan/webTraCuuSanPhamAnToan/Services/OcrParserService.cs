using System.Text.RegularExpressions;

namespace webTraCuuSanPhamAnToan.Services;

public sealed class OcrParserService
{
    private static readonly Regex SplitPattern = new(@"[,;|\r\n]+", RegexOptions.Compiled);

    public IReadOnlyList<string> ParseIngredients(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return Array.Empty<string>();

        return SplitPattern.Split(text)
            .Select(item => Regex.Replace(item.Trim(), @"^[\s\-\d\.\)\(]+|[\s\.\:]+$", ""))
            .Where(item => item.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
