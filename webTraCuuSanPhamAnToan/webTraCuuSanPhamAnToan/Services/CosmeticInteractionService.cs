namespace webTraCuuSanPhamAnToan.Services;

public sealed record IngredientInteractionWarning(
    string GroupA,
    string MatchedA,
    string GroupB,
    string MatchedB,
    string Severity,
    string Reason,
    string Advice);

public sealed record CosmeticActiveOption(string Code, string DisplayName, string ExampleAliases);

public sealed class CosmeticInteractionService(OcrParserService parser)
{
    private sealed record ActiveGroup(string Code, string DisplayName, string[] Keywords);
    private sealed record InteractionRule(string CodeA, string CodeB, string Severity, string Reason, string Advice);

    private static readonly ActiveGroup[] Groups =
    [
        new("RETINOID", "Retinol / Retinoid", ["retinol", "retinoid", "adapalene", "tretinoin", "retinal", "retinaldehyde"]),
        new("VITAMIN_C", "Vitamin C (Ascorbic Acid)", ["vitamin c", "ascorbic acid", "l-ascorbic", "l ascorbic"]),
        new("AHA", "AHA (Glycolic / Lactic Acid)", ["aha", "glycolic acid", "lactic acid", "mandelic acid"]),
        new("BHA", "BHA (Salicylic Acid)", ["bha", "salicylic acid"]),
        new("BENZOYL_PEROXIDE", "Benzoyl Peroxide", ["benzoyl peroxide", "bpo"]),
        new("NIACINAMIDE", "Niacinamide", ["niacinamide", "vitamin b3"]),
        new("KOJIC_ACID", "Kojic Acid", ["kojic acid"]),
        new("ALCOHOL_FRAGRANCE", "Cồn khô / Hương liệu", ["alcohol denat", "con bien tinh", "parfum", "fragrance", "huong lieu"])
    ];

    private static readonly InteractionRule[] Rules =
    [
        new("RETINOID", "VITAMIN_C", "YELLOW",
            "Kết hợp trực tiếp Retinol/Retinoid với Vitamin C nồng độ cao (pH thấp) có thể làm tăng nguy cơ kích ứng, châm chích hoặc đỏ rát da.",
            "Nên tách routine: dùng Vitamin C vào buổi sáng (kèm kem chống nắng) và Retinol vào buổi tối."),
        new("RETINOID", "AHA", "RED",
            "Retinoid kết hợp AHA làm tăng tốc độ thay mới tế bào và tẩy tế bào chết kép, dễ gây bong tróc mạnh và tổn thương hàng rào bảo vệ da.",
            "Không dùng cùng buổi; nên luân phiên cách ngày và tăng cường dưỡng ẩm, chống nắng."),
        new("RETINOID", "BHA", "RED",
            "Retinoid dùng chung BHA (Salicylic Acid) dễ gây khô căng, đỏ rát và nhạy cảm quá mức.",
            "Nên tách buổi sáng/tối hoặc dùng cách ngày nếu da nhạy cảm."),
        new("RETINOID", "BENZOYL_PEROXIDE", "YELLOW",
            "Benzoyl Peroxide có thể làm giảm độ ổn định của một số dạng Retinol truyền thống và làm tăng khô rát.",
            "Nên tách buổi (Benzoyl Peroxide sáng, Retinol tối) hoặc dùng công thức/chỉ dẫn chuyên biệt."),
        new("RETINOID", "ALCOHOL_FRAGRANCE", "YELLOW",
            "Cồn khô hoặc hương liệu có thể làm trầm trọng thêm tình trạng khô, kích ứng khi đang dùng Retinoid.",
            "Ưu tiên sản phẩm không cồn khô và không hương liệu khi kết hợp với Retinoid."),
        new("VITAMIN_C", "AHA", "YELLOW",
            "Cả hai đều hoạt động tốt ở pH thấp, dùng chung có thể gây châm chích, rát da ở người da nhạy cảm.",
            "Nên tách buổi hoặc thử trước trên vùng da nhỏ."),
        new("VITAMIN_C", "BHA", "YELLOW",
            "Kết hợp Vitamin C và Salicylic Acid (BHA) có thể làm tăng khả năng kích ứng trên làn da nhạy cảm.",
            "Nên tách buổi sáng/tối hoặc dùng cách ngày nếu thấy rát."),
        new("VITAMIN_C", "BENZOYL_PEROXIDE", "YELLOW",
            "Benzoyl Peroxide có tính oxy hóa, có thể làm giảm hiệu quả của Vitamin C dạng L-Ascorbic Acid.",
            "Không thoa chồng trực tiếp; tách sáng/tối hoặc dùng xen kẽ ngày."),
        new("AHA", "BHA", "YELLOW",
            "Dùng đồng thời AHA và BHA nồng độ cao làm tăng nguy cơ tẩy da chết quá mức, gây rát và bắt nắng.",
            "Kiểm tra tần suất sử dụng (không nên lạm dụng hằng ngày) và bắt buộc chống nắng."),
        new("BHA", "BENZOYL_PEROXIDE", "YELLOW",
            "Hai hoạt chất trị mụn đều có xu hướng làm khô da; kết hợp cùng lúc dễ gây bong tróc.",
            "Cân nhắc dùng xen kẽ ngày hoặc chỉ chấm điểm Benzoyl Peroxide."),
        new("NIACINAMIDE", "AHA", "YELLOW",
            "Một số người da nhạy cảm có thể gặp đỏ bừng tạm thời khi dùng chung Niacinamide với acid pH thấp.",
            "Theo dõi phản ứng da; nếu đỏ rát thì tách buổi hoặc chờ vài phút giữa các bước."),
        new("NIACINAMIDE", "BHA", "YELLOW",
            "Dùng lớp Niacinamide ngay sau BHA pH thấp có thể gây châm chích nhẹ ở làn da nhạy cảm.",
            "Chờ sản phẩm BHA thấm ráo hoặc dùng cách buổi nếu da dễ kích ứng."),
        new("RETINOID", "KOJIC_ACID", "YELLOW",
            "Cả Retinoid và Kojic Acid đều có khả năng gây kích ứng/nhạy cảm ánh sáng khi phối hợp.",
            "Nên theo dõi mức độ dung nạp và sử dụng kem chống nắng phổ rộng ban ngày.")
    ];

    public IReadOnlyList<CosmeticActiveOption> GetSelectableOptions() =>
        Groups.Select(g => new CosmeticActiveOption(g.Code, g.DisplayName, string.Join(", ", g.Keywords.Take(3)))).ToArray();

    public IReadOnlyList<IngredientInteractionWarning> CheckFromText(string? ingredientText, IEnumerable<string>? selectedGroupCodes = null)
    {
        var detected = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (selectedGroupCodes is not null)
        {
            foreach (var code in selectedGroupCodes)
            {
                var group = Groups.FirstOrDefault(g => g.Code.Equals(code, StringComparison.OrdinalIgnoreCase));
                if (group is not null) detected[group.Code] = group.DisplayName;
            }
        }

        if (!string.IsNullOrWhiteSpace(ingredientText))
        {
            var terms = parser.ParseIngredients(ingredientText);
            foreach (var term in terms)
            {
                var normalized = IngredientNormalizer.Normalize(term);
                foreach (var group in Groups)
                {
                    if (detected.ContainsKey(group.Code)) continue;
                    if (group.Keywords.Any(kw => MatchesKeyword(normalized, kw)))
                    {
                        detected[group.Code] = term.Trim();
                    }
                }
            }
        }

        return EvaluateDetected(detected);
    }

    public IReadOnlyList<IngredientInteractionWarning> CheckFromMatches(IEnumerable<DetailedIngredientMatch> matches)
    {
        var detected = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var match in matches)
        {
            var candidates = new[] { match.CanonicalName, match.Input }.Where(x => !string.IsNullOrWhiteSpace(x));
            foreach (var candidate in candidates)
            {
                var normalized = IngredientNormalizer.Normalize(candidate);
                foreach (var group in Groups)
                {
                    if (detected.ContainsKey(group.Code)) continue;
                    if (group.Keywords.Any(kw => MatchesKeyword(normalized, kw)))
                    {
                        detected[group.Code] = match.CanonicalName ?? match.Input;
                    }
                }
            }
        }

        return EvaluateDetected(detected);
    }

    private static IReadOnlyList<IngredientInteractionWarning> EvaluateDetected(Dictionary<string, string> detected)
    {
        var warnings = new List<IngredientInteractionWarning>();
        foreach (var rule in Rules)
        {
            if (detected.TryGetValue(rule.CodeA, out var matchedA) && detected.TryGetValue(rule.CodeB, out var matchedB))
            {
                var groupA = Groups.First(g => g.Code == rule.CodeA);
                var groupB = Groups.First(g => g.Code == rule.CodeB);
                warnings.Add(new IngredientInteractionWarning(
                    groupA.DisplayName,
                    matchedA,
                    groupB.DisplayName,
                    matchedB,
                    rule.Severity,
                    rule.Reason,
                    rule.Advice));
            }
        }
        return warnings.OrderByDescending(w => w.Severity == "RED" ? 2 : 1).ToArray();
    }

    private static bool MatchesKeyword(string normalizedTerm, string keyword)
    {
        if (string.IsNullOrWhiteSpace(normalizedTerm)) return false;
        if (keyword.Length <= 3)
        {
            // Strict token boundary for short codes like AHA / BHA / BPO
            var tokens = normalizedTerm.Split([' ', '(', ')', '/', '-', ',', ';', '.'], StringSplitOptions.RemoveEmptyEntries);
            return tokens.Contains(keyword, StringComparer.OrdinalIgnoreCase);
        }
        return normalizedTerm.Contains(keyword, StringComparison.OrdinalIgnoreCase);
    }
}
