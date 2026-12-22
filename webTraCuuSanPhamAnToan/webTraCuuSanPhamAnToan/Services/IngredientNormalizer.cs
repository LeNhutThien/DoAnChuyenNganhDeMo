using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace webTraCuuSanPhamAnToan.Services;

public static partial class IngredientNormalizer
{
    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "";
        var normalizedSource = value.Trim()
            .Replace('đ', 'd')
            .Replace('Đ', 'D')
            .Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalizedSource.Length);
        foreach (var character in normalizedSource)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                builder.Append(character);
        }

        return Whitespace().Replace(builder.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant(), " ").Trim();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
