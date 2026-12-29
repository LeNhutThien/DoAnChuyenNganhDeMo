using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Entities;

namespace webTraCuuSanPhamAnToan.Services;

public sealed record IngredientMatch(string Input, string? CanonicalName, string MatchType, string WarningLevel);
public sealed record AnalysisResult(IReadOnlyList<IngredientMatch> Ingredients, IReadOnlyList<string> CrossWarnings, string WarningLevel, string DataCompleteness);

public sealed record DetailedIngredientMatch(
    string Input,
    long? IngredientId,
    string? CanonicalName,
    string MatchType,
    string WarningLevel,
    string GeneralWarningLevel,
    IReadOnlyList<string> GeneralReasons,
    IReadOnlyList<string> PersonalReasons,
    IReadOnlyList<string> Sources);

public sealed record DetailedAnalysisResult(
    long ProductTypeId,
    string ProductTypeName,
    IReadOnlyList<DetailedIngredientMatch> Ingredients,
    IReadOnlyList<string> GeneralWarnings,
    IReadOnlyList<string> PersonalWarnings,
    IReadOnlyList<string> CrossWarnings,
    string WarningLevel,
    string DataCompleteness,
    string Recommendation);

public sealed class AnalysisService(AppDbContext db, OcrParserService parser)
{
    private static readonly Regex CrossWarningPattern = new(
        @"(?:may contain(?: traces of)?|contains traces of|co the chua|có thể chứa|có thể có)[^.;\r\n]*",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public async Task<AnalysisResult> AnalyzeAsync(string? input, long productTypeId, CancellationToken cancellationToken = default)
    {
        var detailed = await AnalyzeDetailedAsync(input, productTypeId, null, cancellationToken);
        return new AnalysisResult(
            detailed.Ingredients.Select(x => new IngredientMatch(x.Input, x.CanonicalName, x.MatchType, x.WarningLevel)).ToArray(),
            detailed.CrossWarnings,
            detailed.WarningLevel,
            detailed.DataCompleteness);
    }

    public sealed class AnalysisContextSnapshot
    {
        internal long ProductTypeId { get; init; }
        internal string ProductTypeName { get; init; } = "UNKNOWN";
        internal List<(long MaThanhPhan, string TenThanhPhan, string Norm, string NameNorm)> NormalizedIngredients { get; init; } = [];
        internal List<(long MaThanhPhan, string Norm, string NameNorm)> NormalizedAliases { get; init; } = [];
        internal List<QuyTacCanhBao> Rules { get; init; } = [];
        internal Dictionary<long, HashSet<long>> RuleTargetLookup { get; init; } = [];
        internal Dictionary<long, string> TargetNames { get; init; } = [];
        internal List<(long AllergyId, string Name, string Normalized, string? Severity)> UserAllergies { get; init; } = [];
        internal Dictionary<long, List<(string AllergyName, string? Severity)>> UserAllergyIngredientMap { get; init; } = [];
        internal HashSet<long> UserTargetIds { get; init; } = [];
    }

    public async Task<DetailedAnalysisResult> AnalyzeDetailedAsync(string? input, long productTypeId, long? userId, CancellationToken cancellationToken = default)
    {
        var snapshot = await LoadSnapshotAsync(productTypeId, userId, cancellationToken);
        return AnalyzeDetailed(input, snapshot);
    }

    public async Task<AnalysisContextSnapshot> LoadSnapshotAsync(long productTypeId, long? userId, CancellationToken cancellationToken = default)
    {
        var productTypeName = await db.LoaiSanPhams.AsNoTracking()
            .Where(x => x.MaLoai == productTypeId)
            .Select(x => x.TenLoai)
            .FirstOrDefaultAsync(cancellationToken) ?? "UNKNOWN";

        var ingredients = await db.ThanhPhans.AsNoTracking()
            .Where(x => x.TrangThai == "HOAT_DONG")
            .Select(x => new { x.MaThanhPhan, x.TenThanhPhan, x.TenChuanHoa })
            .ToListAsync(cancellationToken);
        var aliases = await db.TenGoiKhacs.AsNoTracking()
            .Select(x => new { x.MaThanhPhan, x.TenGoi, x.TenChuanHoa })
            .ToListAsync(cancellationToken);
        var rules = await db.QuyTacCanhBaos.AsNoTracking()
            .Where(x => x.TrangThai == "HOAT_DONG" && (x.MaLoai == null || x.MaLoai == productTypeId))
            .ToListAsync(cancellationToken);
        var ruleTargets = await db.QuyTacDoiTuongs.AsNoTracking()
            .ToListAsync(cancellationToken);
        var ruleTargetLookup = ruleTargets.GroupBy(x => x.MaQuyTac).ToDictionary(g => g.Key, g => g.Select(x => x.MaDoiTuong).ToHashSet());
        var targetNames = await db.DoiTuongCanhBaos.AsNoTracking()
            .ToDictionaryAsync(x => x.MaDoiTuong, x => x.TenDoiTuong, cancellationToken);

        var userAllergies = new List<(long AllergyId, string Name, string Normalized, string? Severity)>();
        var userAllergyIngredientMap = new Dictionary<long, List<(string AllergyName, string? Severity)>>();
        var userTargetIds = new HashSet<long>();

        if (userId.HasValue)
        {
            var rawAllergies = await (
                from ua in db.NguoiDungDiUngs.AsNoTracking()
                join a in db.DiUngs.AsNoTracking() on ua.MaDiUng equals a.MaDiUng
                where ua.MaTaiKhoan == userId.Value
                select new { a.MaDiUng, a.TenDiUng, ua.MucDo }
            ).ToListAsync(cancellationToken);

            foreach (var item in rawAllergies)
            {
                userAllergies.Add((item.MaDiUng, item.TenDiUng, IngredientNormalizer.Normalize(item.TenDiUng), item.MucDo));
            }

            if (rawAllergies.Count > 0)
            {
                var allergyIds = rawAllergies.Select(x => x.MaDiUng).ToHashSet();
                var allergyInfo = rawAllergies.ToDictionary(x => x.MaDiUng, x => (x.TenDiUng, x.MucDo));
                var links = await db.DiUngThanhPhans.AsNoTracking()
                    .Where(x => allergyIds.Contains(x.MaDiUng))
                    .ToListAsync(cancellationToken);
                foreach (var link in links)
                {
                    if (!userAllergyIngredientMap.TryGetValue(link.MaThanhPhan, out var list))
                    {
                        list = [];
                        userAllergyIngredientMap[link.MaThanhPhan] = list;
                    }
                    list.Add(allergyInfo[link.MaDiUng]);
                }
            }

            userTargetIds = (await db.NguoiDungDoiTuongs.AsNoTracking()
                .Where(x => x.MaTaiKhoan == userId.Value)
                .Select(x => x.MaDoiTuong)
                .ToListAsync(cancellationToken)).ToHashSet();
        }

        var normalizedIngredients = ingredients
            .Select(x => (x.MaThanhPhan, x.TenThanhPhan, IngredientNormalizer.Normalize(x.TenChuanHoa ?? x.TenThanhPhan), IngredientNormalizer.Normalize(x.TenThanhPhan)))
            .ToList();
        var normalizedAliases = aliases
            .Select(x => (x.MaThanhPhan, IngredientNormalizer.Normalize(x.TenChuanHoa ?? x.TenGoi), IngredientNormalizer.Normalize(x.TenGoi)))
            .ToList();

        return new AnalysisContextSnapshot
        {
            ProductTypeId = productTypeId,
            ProductTypeName = productTypeName,
            NormalizedIngredients = normalizedIngredients,
            NormalizedAliases = normalizedAliases,
            Rules = rules,
            RuleTargetLookup = ruleTargetLookup,
            TargetNames = targetNames,
            UserAllergies = userAllergies,
            UserAllergyIngredientMap = userAllergyIngredientMap,
            UserTargetIds = userTargetIds
        };
    }

    public DetailedAnalysisResult AnalyzeDetailed(string? input, AnalysisContextSnapshot snapshot)
    {
        var productTypeId = snapshot.ProductTypeId;
        var productTypeName = snapshot.ProductTypeName;
        var normalizedIngredients = snapshot.NormalizedIngredients;
        var normalizedAliases = snapshot.NormalizedAliases;
        var rules = snapshot.Rules;
        var ruleTargetLookup = snapshot.RuleTargetLookup;
        var targetNames = snapshot.TargetNames;
        var userAllergies = snapshot.UserAllergies;
        var userAllergyIngredientMap = snapshot.UserAllergyIngredientMap;
        var userTargetIds = snapshot.UserTargetIds;

        var crossWarnings = CrossWarningPattern.Matches(input ?? "")
            .Select(match => match.Value.Trim())
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        var ingredientText = CrossWarningPattern.Replace(input ?? "", " ");
        var terms = parser.ParseIngredients(ingredientText);

        // Annotate cross-contamination notes matching user allergies without treating them as confirmed ingredients
        var personalWarnings = new List<string>();
        var generalWarnings = new List<string>();
        if (userAllergies.Count > 0 && crossWarnings.Count > 0)
        {
            foreach (var cw in crossWarnings)
            {
                var cwNorm = IngredientNormalizer.Normalize(cw);
                foreach (var allergy in userAllergies)
                {
                    if (!string.IsNullOrEmpty(allergy.Normalized) && cwNorm.Contains(allergy.Normalized, StringComparison.Ordinal))
                    {
                        personalWarnings.Add($"Cảnh báo chéo liên quan dị ứng {allergy.Name}: \"{cw}\"");
                    }
                }
            }
        }

        var matches = new List<DetailedIngredientMatch>();
        foreach (var term in terms)
        {
            var normalized = IngredientNormalizer.Normalize(term);
            var exact = normalizedIngredients.FirstOrDefault(x => x.Norm == normalized || x.NameNorm == normalized);
            if (exact == default)
            {
                var alias = normalizedAliases.FirstOrDefault(x => x.Norm == normalized || x.NameNorm == normalized);
                if (alias != default)
                    exact = normalizedIngredients.FirstOrDefault(x => x.MaThanhPhan == alias.MaThanhPhan);
            }

            string matchType;
            var matched = exact;
            if (matched != default)
            {
                matchType = "EXACT";
            }
            else if (normalized.Length >= 5)
            {
                var maxDistance = Math.Max(1, normalized.Length / 5);
                var candidates = normalizedIngredients
                    .Select(x => new { Ingredient = x, Distance = LevenshteinMatcher.Distance(normalized, x.Norm, maxDistance) })
                    .Where(x => x.Ingredient.Norm.Length >= 5 && x.Distance <= maxDistance)
                    .OrderBy(x => x.Distance)
                    .Take(2)
                    .ToList();

                // Reject ambiguous ties per SRS 4.4
                if (candidates.Count == 1 || (candidates.Count == 2 && candidates[0].Distance < candidates[1].Distance))
                {
                    matched = candidates[0].Ingredient;
                    matchType = "FUZZY";
                }
                else
                {
                    matchType = "UNKNOWN";
                }
            }
            else
            {
                matchType = "UNKNOWN";
            }

            if (matched == default)
            {
                matches.Add(new DetailedIngredientMatch(term, null, null, "UNKNOWN", "UNKNOWN", "UNKNOWN", [], [], []));
                continue;
            }

            var generalReasons = new List<string>();
            var personalReasons = new List<string>();
            var sources = new List<string>();
            var highestLevel = "GREEN";
            var highestGeneralLevel = "GREEN";

            void Promote(string level)
            {
                if (Rank(level) > Rank(highestLevel)) highestLevel = level;
            }

            foreach (var rule in rules.Where(r => r.MaThanhPhan == matched.MaThanhPhan))
            {
                var hasTargets = ruleTargetLookup.TryGetValue(rule.MaQuyTac, out var targets) && targets.Count > 0;
                if (!hasTargets)
                {
                    Promote(rule.MucCanhBao);
                    if (Rank(rule.MucCanhBao) > Rank(highestGeneralLevel))
                        highestGeneralLevel = rule.MucCanhBao;
                    if (rule.MucCanhBao is "RED" or "YELLOW" && !string.IsNullOrWhiteSpace(rule.DieuKienCanhBao))
                    {
                        var reason = $"{matched.TenThanhPhan}: {rule.DieuKienCanhBao}";
                        generalReasons.Add(rule.DieuKienCanhBao);
                        generalWarnings.Add(reason);
                    }
                    if (!string.IsNullOrWhiteSpace(rule.NguonThamKhao))
                        sources.Add(rule.NguonThamKhao);
                }
                else if (userTargetIds.Count > 0)
                {
                    var matchedTargetNames = targets!.Where(t => userTargetIds.Contains(t))
                        .Select(t => targetNames.GetValueOrDefault(t, "Nhóm đã chọn"))
                        .ToList();
                    if (matchedTargetNames.Count > 0)
                    {
                        Promote(rule.MucCanhBao);
                        var targetLabel = string.Join(", ", matchedTargetNames);
                        var desc = string.IsNullOrWhiteSpace(rule.DieuKienCanhBao)
                            ? $"Cần lưu ý đối với nhóm: {targetLabel}"
                            : $"{rule.DieuKienCanhBao} (Nhóm: {targetLabel})";
                        personalReasons.Add(desc);
                        personalWarnings.Add($"{matched.TenThanhPhan}: {desc}");
                        if (!string.IsNullOrWhiteSpace(rule.NguonThamKhao))
                            sources.Add(rule.NguonThamKhao);
                    }
                }
            }

            if (userAllergyIngredientMap.TryGetValue(matched.MaThanhPhan, out var allergyMatches))
            {
                foreach (var (allergyName, severity) in allergyMatches)
                {
                    Promote("RED");
                    var severitySuffix = string.IsNullOrWhiteSpace(severity) ? "" : $" (mức độ: {severity})";
                    var desc = $"Trùng với dị ứng {allergyName}{severitySuffix}";
                    personalReasons.Add(desc);
                    personalWarnings.Add($"{matched.TenThanhPhan}: {desc}");
                }
            }

            matches.Add(new DetailedIngredientMatch(
                term,
                matched.MaThanhPhan,
                matched.TenThanhPhan,
                matchType,
                highestLevel,
                highestGeneralLevel,
                generalReasons.Distinct().ToArray(),
                personalReasons.Distinct().ToArray(),
                sources.Distinct().ToArray()));
        }

        var hasUnknown = matches.Count == 0 || matches.Any(x => x.MatchType == "UNKNOWN");
        var dataCompleteness = hasUnknown ? "PARTIAL" : "FULL";

        string warningLevel;
        if (terms.Count == 0)
            warningLevel = "UNKNOWN";
        else if (matches.Any(x => x.WarningLevel == "RED"))
            warningLevel = "RED";
        else if (matches.Any(x => x.WarningLevel == "YELLOW"))
            warningLevel = "YELLOW";
        else if (hasUnknown)
            warningLevel = "UNKNOWN";
        else
            warningLevel = "GREEN";

        var recommendation = warningLevel switch
        {
            "RED" => "Phát hiện thành phần cần tránh theo dị ứng/hồ sơ cá nhân hoặc quy tắc cảnh báo mức ĐỎ.",
            "YELLOW" => hasUnknown
                ? "Có thành phần cần thận trọng và một số thành phần chưa nhận diện được; nên xem kỹ nhãn sản phẩm."
                : "Có thành phần cần thận trọng tùy điều kiện và đối tượng sử dụng.",
            "GREEN" => "Chưa phát hiện yếu tố cảnh báo theo dữ liệu hiện có (không đồng nghĩa an toàn tuyệt đối).",
            _ => "Chưa đủ dữ liệu để đưa ra đánh giá đáng tin cậy. Hãy kiểm tra thêm nhãn gốc hoặc đóng góp dữ liệu."
        };

        return new DetailedAnalysisResult(
            productTypeId,
            productTypeName,
            matches,
            generalWarnings.Distinct().ToArray(),
            personalWarnings.Distinct().ToArray(),
            crossWarnings,
            warningLevel,
            dataCompleteness,
            recommendation);
    }

    public async Task<long> SaveHistoryAsync(
        long userId,
        long? productId,
        string scanType,
        string? scanValue,
        DetailedAnalysisResult result,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var history = new LichSuQuet
        {
            MaTaiKhoan = userId,
            MaSanPham = productId,
            LoaiQuet = scanType,
            GiaTriQuet = scanValue,
            NgayQuet = DateTime.UtcNow,
            TrangThai = "HOAN_THANH"
        };
        db.LichSuQuets.Add(history);
        await db.SaveChangesAsync(cancellationToken);

        var unknownCount = result.Ingredients.Count(x => x.MatchType == "UNKNOWN");
        var analysis = new KetQuaPhanTich
        {
            MaLichSu = history.MaLichSu,
            MucTongQuan = result.WarningLevel,
            TongSoThanhPhan = result.Ingredients.Count,
            SoThanhPhanChuaBiet = unknownCount,
            KetLuan = result.Recommendation,
            NgayPhanTich = DateTime.UtcNow,
            DoDayDu = result.DataCompleteness
        };
        db.KetQuaPhanTichs.Add(analysis);
        await db.SaveChangesAsync(cancellationToken);

        foreach (var item in result.Ingredients)
        {
            var source = item.Sources.FirstOrDefault();
            var label = item.CanonicalName ?? item.Input;
            if (label.Length > 200) label = label[..200];
            if (item.PersonalReasons.Count > 0)
            {
                db.ChiTietCanhBaos.Add(new ChiTietCanhBao
                {
                    MaKetQua = analysis.MaKetQua,
                    MaThanhPhan = item.IngredientId,
                    TenNhanDien = label,
                    MucCanhBao = item.WarningLevel,
                    LyDo = string.Join("; ", item.PersonalReasons),
                    NguonCanhBao = source,
                    LoaiCanhBao = "CA_NHAN"
                });
            }
            if (item.GeneralReasons.Count > 0)
            {
                db.ChiTietCanhBaos.Add(new ChiTietCanhBao
                {
                    MaKetQua = analysis.MaKetQua,
                    MaThanhPhan = item.IngredientId,
                    TenNhanDien = label,
                    MucCanhBao = item.GeneralWarningLevel,
                    LyDo = string.Join("; ", item.GeneralReasons),
                    NguonCanhBao = source,
                    LoaiCanhBao = "CHUNG"
                });
            }
        }

        foreach (var cw in result.CrossWarnings)
        {
            db.ChiTietCanhBaos.Add(new ChiTietCanhBao
            {
                MaKetQua = analysis.MaKetQua,
                MaThanhPhan = null,
                TenNhanDien = cw.Length > 195 ? cw[..195] : cw,
                MucCanhBao = "YELLOW",
                LyDo = "Cảnh báo nhiễm chéo từ nhãn sản phẩm (không khẳng định là thành phần chính).",
                NguonCanhBao = null,
                LoaiCanhBao = "CHEO"
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return history.MaLichSu;
    }

    private static int Rank(string level) => level switch { "RED" => 3, "YELLOW" => 2, "UNKNOWN" => 1, _ => 0 };
}
