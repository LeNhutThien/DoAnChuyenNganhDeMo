using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.ViewModels;
using webTraCuuSanPhamAnToan.Services;

namespace webTraCuuSanPhamAnToan.Controllers;

[AllowAnonymous]
[Route("analyze")]
public sealed class UserAnalysisController(
    AppDbContext db,
    AnalysisService analysisService,
    ExternalBarcodeLookupService externalLookup,
    CosmeticInteractionService interactionService,
    ProductRecommendationService recommendationService) : WebBaseController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? mode, string? barcode, bool autoScan = false, CancellationToken cancellationToken = default)
    {
        var normalizedMode = mode is "ocr" or "interactions" ? mode : "barcode";
        var model = new UserAnalysisPageViewModel
        {
            Mode = normalizedMode,
            Barcode = barcode
        };
        await PopulateOptions(model, cancellationToken);
        ViewBag.AutoScan = autoScan;
        return View("~/Views/UserAnalysis/Index.cshtml", model);
    }

    [HttpPost("barcode")]
    public async Task<IActionResult> AnalyzeBarcode(string? barcode, long? productTypeId, CancellationToken cancellationToken)
    {
        var model = new UserAnalysisPageViewModel
        {
            Mode = "barcode",
            Barcode = barcode?.Trim(),
            ProductTypeId = productTypeId
        };
        await PopulateOptions(model, cancellationToken);

        if (string.IsNullOrWhiteSpace(model.Barcode))
        {
            model.LookupMessage = "Vui lòng nhập hoặc quét mã vạch (ví dụ: 8939990000016, 3017620422003, hoặc mỹ phẩm 3337875597388).";
            return View("~/Views/UserAnalysis/Index.cshtml", model);
        }

        var product = await db.SanPhams.AsNoTracking()
            .Include(x => x.LoaiSanPham)
            .Include(x => x.DanhMuc)
            .SingleOrDefaultAsync(x => x.MaVach == model.Barcode && x.TrangThai == "DANG_HOAT_DONG", cancellationToken);

        var userId = TryGetUserId();

        if (product is null)
        {
            var allTypes = await db.LoaiSanPhams.AsNoTracking().ToListAsync(cancellationToken);
            var selectedType = productTypeId.HasValue
                ? allTypes.SingleOrDefault(x => x.MaLoai == productTypeId.Value)
                : null;

            // Multi-source lookup: OFF v3 (auto), OFF v2 (food), OBF v2 (cosmetic), OPF v2 (general), UPCitemdb (fallback)
            var external = await externalLookup.LookupAsync(model.Barcode, selectedType?.TenLoai, cancellationToken);
            model.ExternalSourcesTried = external.SourcesTried;
            model.ExternalNotices = external.Notices;

            if (external.Found && external.Product is not null)
            {
                model.ExternalProduct = external.Product;
                model.IsPersonalized = userId.HasValue;

                // Determine analysis type: explicit selection wins, otherwise use detected type from external API
                var effectiveType = selectedType
                    ?? (external.Product.DetectedProductType is not null
                        ? allTypes.FirstOrDefault(t => t.TenLoai == external.Product.DetectedProductType)
                        : null);

                if (effectiveType is not null)
                    model.ProductTypeId = effectiveType.MaLoai;

                if (effectiveType is not null && !string.IsNullOrWhiteSpace(external.Product.IngredientText))
                {
                    // Always run our own Analysis Engine (never rely on experimental Open Beauty Facts analysis tags)
                    var extResult = await analysisService.AnalyzeDetailedAsync(
                        external.Product.IngredientText, effectiveType.MaLoai, userId, cancellationToken);
                    model.Result = extResult;

                    if (effectiveType.TenLoai == "MY_PHAM")
                        model.Interactions = interactionService.CheckFromMatches(extResult.Ingredients);

                    model.SaferAlternatives = await recommendationService.FindSaferAlternativesAsync(
                        effectiveType.MaLoai, null, null, extResult.WarningLevel, userId, maxResults: 4, cancellationToken: cancellationToken);

                    if (userId.HasValue)
                    {
                        model.SavedHistoryId = await analysisService.SaveHistoryAsync(
                            userId.Value, null, "BARCODE", $"{model.Barcode} ({external.Product.SourceCode} - {external.Product.ProductName})", extResult, cancellationToken);
                    }
                }
                else if (external.Product.IdentityOnly)
                {
                    // UPCitemdb or Open Facts record without ingredient text
                    model.LookupMessage = $"Đã nhận diện sản phẩm từ {external.Product.SourceName}, nhưng nguồn này chưa có bảng thành phần để phân tích cảnh báo. Bạn có thể chuyển sang tab Phân tích bảng thành phần (OCR / Nhập tay) hoặc gửi đóng góp.";
                }
                else
                {
                    model.NeedsProductTypeSelection = true;
                    model.LookupMessage = $"Đã tìm thấy sản phẩm \"{external.Product.ProductName}\" từ {external.Product.SourceName}, nhưng chưa xác định được loại sản phẩm (Thực phẩm hoặc Mỹ phẩm). Vui lòng chọn loại sản phẩm ở ô bên dưới rồi nhấn \"Tra cứu & phân tích\" lại.";
                }

                return View("~/Views/UserAnalysis/Index.cshtml", model);
            }

            var triedText = external.SourcesTried.Count > 0 ? $" (đã kiểm tra: {string.Join(", ", external.SourcesTried)})" : "";
            model.LookupMessage = $"Không tìm thấy mã vạch \"{model.Barcode}\" trong cơ sở dữ liệu nội bộ lẫn các nguồn quốc tế{triedText}. Bạn có thể phân tích bảng thành phần trực tiếp hoặc đóng góp sản phẩm mới.";
            return View("~/Views/UserAnalysis/Index.cshtml", model);
        }

        // BR12: always use the product's stored type from DB (client cannot override)
        var structuredNames = await db.SanPhamThanhPhans.AsNoTracking()
            .Include(x => x.ThanhPhan)
            .Where(x => x.MaSanPham == product.MaSanPham && x.ThanhPhan != null)
            .OrderBy(x => x.ViTri)
            .Select(x => x.ThanhPhan!.TenThanhPhan)
            .ToListAsync(cancellationToken);

        var ingredientText = !string.IsNullOrWhiteSpace(product.NguyenVanThanhPhan)
            ? product.NguyenVanThanhPhan
            : string.Join(", ", structuredNames);

        var internalResult = await analysisService.AnalyzeDetailedAsync(ingredientText, product.MaLoai, userId, cancellationToken);

        model.FoundProduct = product;
        model.ProductTypeId = product.MaLoai;
        model.Result = internalResult;
        model.IsPersonalized = userId.HasValue;

        if (product.LoaiSanPham?.TenLoai == "MY_PHAM")
            model.Interactions = interactionService.CheckFromMatches(internalResult.Ingredients);

        model.SaferAlternatives = await recommendationService.FindSaferAlternativesAsync(
            product.MaLoai, product.MaDanhMuc, product.MaSanPham, internalResult.WarningLevel, userId, maxResults: 4, cancellationToken: cancellationToken);

        if (userId.HasValue)
        {
            model.IsFavorite = await db.SanPhamYeuThichs.AsNoTracking()
                .AnyAsync(x => x.MaTaiKhoan == userId.Value && x.MaSanPham == product.MaSanPham, cancellationToken);
            model.SavedHistoryId = await analysisService.SaveHistoryAsync(
                userId.Value, product.MaSanPham, "BARCODE", product.MaVach, internalResult, cancellationToken);
        }

        return View("~/Views/UserAnalysis/Index.cshtml", model);
    }

    [HttpPost("ocr")]
    public async Task<IActionResult> AnalyzeOcr(long? productTypeId, string? ocrText, CancellationToken cancellationToken)
    {
        var model = new UserAnalysisPageViewModel
        {
            Mode = "ocr",
            ProductTypeId = productTypeId,
            OcrText = ocrText
        };
        await PopulateOptions(model, cancellationToken);

        if (!productTypeId.HasValue)
        {
            model.LookupMessage = "Vui lòng chọn loại sản phẩm (Thực phẩm hoặc Mỹ phẩm).";
            return View("~/Views/UserAnalysis/Index.cshtml", model);
        }
        var productType = await db.LoaiSanPhams.AsNoTracking().SingleOrDefaultAsync(x => x.MaLoai == productTypeId.Value, cancellationToken);
        if (productType is null)
        {
            model.LookupMessage = "Loại sản phẩm không hợp lệ.";
            return View("~/Views/UserAnalysis/Index.cshtml", model);
        }
        if (string.IsNullOrWhiteSpace(ocrText))
        {
            model.LookupMessage = "Vui lòng nhập hoặc dán nội dung bảng thành phần cần phân tích.";
            return View("~/Views/UserAnalysis/Index.cshtml", model);
        }

        var userId = TryGetUserId();
        var result = await analysisService.AnalyzeDetailedAsync(ocrText, productTypeId.Value, userId, cancellationToken);
        model.Result = result;
        model.IsPersonalized = userId.HasValue;

        if (productType.TenLoai == "MY_PHAM")
            model.Interactions = interactionService.CheckFromMatches(result.Ingredients);

        model.SaferAlternatives = await recommendationService.FindSaferAlternativesAsync(
            productType.MaLoai, null, null, result.WarningLevel, userId, maxResults: 4, cancellationToken: cancellationToken);

        if (userId.HasValue)
        {
            var preview = ocrText.Trim();
            if (preview.Length > 4000) preview = preview[..4000];
            model.SavedHistoryId = await analysisService.SaveHistoryAsync(
                userId.Value, null, "OCR", preview, result, cancellationToken);
        }

        return View("~/Views/UserAnalysis/Index.cshtml", model);
    }

    [HttpPost("interactions")]
    public async Task<IActionResult> CheckInteractions(string[]? activeCodes, string? routineText, CancellationToken cancellationToken)
    {
        var model = new UserAnalysisPageViewModel
        {
            Mode = "interactions",
            RoutineText = routineText,
            SelectedActiveCodes = (activeCodes ?? []).ToHashSet(StringComparer.OrdinalIgnoreCase),
            InteractionChecked = true
        };
        await PopulateOptions(model, cancellationToken);

        if (model.SelectedActiveCodes.Count == 0 && string.IsNullOrWhiteSpace(routineText))
        {
            model.LookupMessage = "Hãy chọn ít nhất 2 hoạt chất hoặc nhập danh sách thành phần mỹ phẩm cần kiểm tra.";
            model.InteractionChecked = false;
            return View("~/Views/UserAnalysis/Index.cshtml", model);
        }

        model.Interactions = interactionService.CheckFromText(routineText, model.SelectedActiveCodes);
        return View("~/Views/UserAnalysis/Index.cshtml", model);
    }

    private async Task PopulateOptions(UserAnalysisPageViewModel model, CancellationToken cancellationToken)
    {
        model.ProductTypes = await db.LoaiSanPhams.AsNoTracking()
            .OrderBy(x => x.MaLoai)
            .Select(x => new SelectListItem(
                x.TenLoai == "THUC_PHAM" ? "Thực phẩm" : x.TenLoai == "MY_PHAM" ? "Mỹ phẩm" : x.TenLoai,
                x.MaLoai.ToString(),
                model.ProductTypeId == x.MaLoai))
            .ToListAsync(cancellationToken);
        model.CosmeticActiveOptions = interactionService.GetSelectableOptions();
    }

    private long? TryGetUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.TryParse(raw, out var id) ? id : null;
    }
}
