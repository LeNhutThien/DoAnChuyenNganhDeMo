using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Entities;

namespace webTraCuuSanPhamAnToan.Services;

public sealed record SaferAlternativeProduct(
    SanPham Product,
    string WarningLevel,
    string DataCompleteness,
    bool SameCategory,
    string Summary);

public sealed class ProductRecommendationService(AppDbContext db, AnalysisService analysisService)
{
    public async Task<IReadOnlyList<SaferAlternativeProduct>> FindSaferAlternativesAsync(
        long productTypeId,
        long? categoryId,
        long? excludeProductId,
        string currentWarningLevel,
        long? userId,
        int maxResults = 4,
        CancellationToken cancellationToken = default)
    {
        var currentRank = Rank(currentWarningLevel);
        // If current product is already GREEN, no need to suggest "safer" replacements
        if (currentWarningLevel == "GREEN") return [];

        var candidates = await db.SanPhams.AsNoTracking()
            .Include(x => x.LoaiSanPham)
            .Include(x => x.DanhMuc)
            .Where(x => x.TrangThai == "DANG_HOAT_DONG"
                && x.MaLoai == productTypeId
                && (!excludeProductId.HasValue || x.MaSanPham != excludeProductId.Value))
            .OrderByDescending(x => categoryId.HasValue && x.MaDanhMuc == categoryId.Value)
            .ThenByDescending(x => x.TrangThaiXacMinh == "DA_XAC_MINH")
            .ThenBy(x => x.TenSanPham)
            .Take(20)
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0) return [];

        var candidateIds = candidates.Select(x => x.MaSanPham).ToList();
        var structuredMap = await db.SanPhamThanhPhans.AsNoTracking()
            .Include(x => x.ThanhPhan)
            .Where(x => candidateIds.Contains(x.MaSanPham) && x.ThanhPhan != null)
            .OrderBy(x => x.ViTri)
            .GroupBy(x => x.MaSanPham)
            .ToDictionaryAsync(g => g.Key, g => string.Join(", ", g.Select(x => x.ThanhPhan!.TenThanhPhan)), cancellationToken);

        var snapshot = await analysisService.LoadSnapshotAsync(productTypeId, userId, cancellationToken);
        var evaluated = new List<SaferAlternativeProduct>();
        foreach (var item in candidates)
        {
            var text = !string.IsNullOrWhiteSpace(item.NguyenVanThanhPhan)
                ? item.NguyenVanThanhPhan
                : structuredMap.GetValueOrDefault(item.MaSanPham, "");
            if (string.IsNullOrWhiteSpace(text)) continue;

            var analysis = analysisService.AnalyzeDetailed(text, snapshot);
            var itemRank = Rank(analysis.WarningLevel);

            var isSafer = currentWarningLevel == "UNKNOWN"
                ? analysis.WarningLevel is "GREEN" or "YELLOW"
                : itemRank < currentRank;

            if (!isSafer) continue;

            var sameCat = categoryId.HasValue && item.MaDanhMuc == categoryId.Value;
            var summary = analysis.WarningLevel switch
            {
                "GREEN" => "Chưa phát hiện cảnh báo theo hồ sơ hiện tại.",
                "YELLOW" => "Mức cảnh báo thấp hơn (cần thận trọng).",
                _ => "Ít rủi ro hơn sản phẩm hiện tại."
            };
            evaluated.Add(new SaferAlternativeProduct(item, analysis.WarningLevel, analysis.DataCompleteness, sameCat, summary));
        }

        return evaluated
            .OrderByDescending(x => x.SameCategory)
            .ThenBy(x => Rank(x.WarningLevel))
            .ThenByDescending(x => x.DataCompleteness == "FULL")
            .ThenByDescending(x => x.Product.TrangThaiXacMinh == "DA_XAC_MINH")
            .Take(maxResults)
            .ToArray();
    }

    private static int Rank(string level) => level switch
    {
        "GREEN" => 0,
        "YELLOW" => 1,
        "UNKNOWN" => 2,
        "RED" => 3,
        _ => 2
    };
}
