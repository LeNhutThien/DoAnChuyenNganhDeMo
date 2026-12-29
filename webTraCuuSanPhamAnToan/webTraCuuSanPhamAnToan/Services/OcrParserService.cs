using System.Text.RegularExpressions;

namespace webTraCuuSanPhamAnToan.Services;

public sealed partial class OcrParserService
{
    private static readonly Regex SplitPattern = new(@"[,;|\r\n]+", RegexOptions.Compiled);
    private static readonly Regex EmphasisPattern = new(@"[_*]+", RegexOptions.Compiled);
    private static readonly Regex PercentagePattern = new(@"\b\d+(?:[.,]\d+)?\s*%", RegexOptions.Compiled);
    private static readonly Regex ParenthesesPattern = new(@"\(([^()]+)\)", RegexOptions.Compiled);
    private static readonly Regex InnerSplitPattern = new(@"\s+[-–/]\s+|[:]", RegexOptions.Compiled);
    private static readonly Regex TrimEdgePattern = new(@"^[\s\-\d\.\)\(]+|[\s\.\:]+$", RegexOptions.Compiled);

    public IReadOnlyList<string> ParseIngredients(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return Array.Empty<string>();

        var cleaned = EmphasisPattern.Replace(text, " ");
        cleaned = PercentagePattern.Replace(cleaned, " ");

        var results = new List<string>();
        foreach (var rawSegment in SplitPattern.Split(cleaned))
        {
            var outer = ParenthesesPattern.Replace(rawSegment, m =>
            {
                foreach (var innerPart in InnerSplitPattern.Split(m.Groups[1].Value))
                {
                    var item = CleanToken(innerPart);
                    if (item.Length > 0) results.Add(item);
                }
                return " ";
            });

            var cleanedOuter = CleanToken(outer);
            if (cleanedOuter.Length > 0) results.Add(cleanedOuter);
        }

        return results.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static string CleanToken(string value)
        => TrimEdgePattern.Replace(value.Trim(), "").Trim();
}
