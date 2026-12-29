using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Api;
using webTraCuuSanPhamAnToan.Models.Entities;
using webTraCuuSanPhamAnToan.Services;

namespace webTraCuuSanPhamAnToan.Controllers.Api;

[Route("api/analyze")]
[AllowAnonymous]
public sealed class AnalyzeApiController(
    AppDbContext db,
    AnalysisService analysisService,
    ExternalBarcodeLookupService externalLookup,
    CosmeticInteractionService interactionService,
    ProductRecommendationService recommendationService) : ApiControllerBase
{
    [HttpPost("barcode")]
    public async Task<IActionResult> AnalyzeBarcode([FromBody] AnalyzeBarcodeRequest request, CancellationToken cancellationToken)
    {
        var barcode = request.Barcode.Trim();
        if (string.IsNullOrWhiteSpace(barcode))
            return BadRequestError("Vui lòng nhập hoặc quét mã vạch.", "INVALID_BARCODE");

        var userId = await TryGetBearerUserIdAsync();

        var product = await db.SanPhams.AsNoTracking()
            .Include(x => x.LoaiSanPham)
            .Include(x => x.DanhMuc)
            .SingleOrDefaultAsync(x => x.MaVach == barcode && x.TrangThai == "DANG_HOAT_DONG", cancellationToken);

        if (product is not null)
        {
            // BR12: never allow client to override product type when barcode exists in DB
            var structuredNames = await db.SanPhamThanhPhans.AsNoTracking()
                .Include(x => x.ThanhPhan)
                .Where(x => x.MaSanPham == product.MaSanPham && x.ThanhPhan != null)
                .OrderBy(x => x.ViTri)
                .Select(x => x.ThanhPhan!.TenThanhPhan)
                .ToListAsync(cancellationToken);

            var ingredientText = !string.IsNullOrWhiteSpace(product.NguyenVanThanhPhan)
                ? product.NguyenVanThanhPhan
                : string.Join(", ", structuredNames);

            var result = await analysisService.AnalyzeDetailedAsync(ingredientText, product.MaLoai, userId, cancellationToken);
            var interactions = product.LoaiSanPham?.TenLoai == "MY_PHAM"
                ? interactionService.CheckFromMatches(result.Ingredients)
                : [];
            var alternatives = await recommendationService.FindSaferAlternativesAsync(
                product.MaLoai, product.MaDanhMuc, product.MaSanPham, result.WarningLevel, userId, 4, cancellationToken);

            long? savedHistoryId = null;
            if (userId.HasValue)
            {
                savedHistoryId = await analysisService.SaveHistoryAsync(
                    userId.Value, product.MaSanPham, "BARCODE", product.MaVach, result, cancellationToken);
            }

            return OkResponse(MapAnalysisResponse(
                result,
                product: ProductsApiController.MapSummary(product),
                externalProduct: null,
                isPersonalized: userId.HasValue,
                needsProductTypeSelection: false,
                savedHistoryId: savedHistoryId,
                dataSource: new DataSourceInfoDto
                {
                    SourceCode = product.NguonDuLieu ?? "INTERNAL_DB",
                    SourceName = string.IsNullOrWhiteSpace(product.NguonDuLieu) ? "Cơ sở dữ liệu nội bộ" : product.NguonDuLieu,
                    VerificationStatus = product.TrangThaiXacMinh,
                    IsExternal = false,
                    IdentityOnly = false
                },
                interactions: interactions,
                alternatives: alternatives), "Phân tích mã vạch thành công.");
        }

        // External lookup fallback
        var allTypes = await db.LoaiSanPhams.AsNoTracking().ToListAsync(cancellationToken);
        var selectedType = ResolveProductType(allTypes, request.ProductTypeId, request.ProductType);
        if ((request.ProductTypeId.HasValue || !string.IsNullOrWhiteSpace(request.ProductType)) && selectedType is null)
            return BadRequestError("Loại sản phẩm không hợp lệ (chỉ hỗ trợ THUC_PHAM hoặc MY_PHAM).", "INVALID_PRODUCT_TYPE");

        var external = await externalLookup.LookupAsync(barcode, selectedType?.TenLoai, cancellationToken);
        if (!external.Found || external.Product is null)
        {
            return NotFound(ApiResponse<object>.Fail(
                $"Không tìm thấy mã vạch \"{barcode}\" trong cơ sở dữ liệu nội bộ lẫn các nguồn quốc tế.",
                "BARCODE_NOT_FOUND",
                new { sourcesTried = external.SourcesTried, notices = external.Notices }));
        }

        var extProd = external.Product;
        var effectiveType = selectedType
            ?? (extProd.DetectedProductType is not null
                ? allTypes.FirstOrDefault(t => t.TenLoai == extProd.DetectedProductType)
                : null);

        var sourceInfo = new DataSourceInfoDto
        {
            SourceCode = extProd.SourceCode,
            SourceName = extProd.SourceName,
            SourceUrl = extProd.SourceUrl,
            VerificationStatus = "CHUA_XAC_MINH",
            IsExternal = true,
            IdentityOnly = extProd.IdentityOnly,
            SourcesTried = external.SourcesTried,
            Notices = external.Notices
        };

        var extSummary = new ExternalProductSummaryDto
        {
            Barcode = extProd.Barcode,
            ProductName = extProd.ProductName,
            Brand = extProd.Brand,
            Origin = extProd.Origin,
            IngredientText = extProd.IngredientText,
            ImageUrl = extProd.ImageUrl,
            Categories = extProd.Categories,
            DetectedProductType = extProd.DetectedProductType
        };

        if (effectiveType is not null && !string.IsNullOrWhiteSpace(extProd.IngredientText))
        {
            var extResult = await analysisService.AnalyzeDetailedAsync(
                extProd.IngredientText, effectiveType.MaLoai, userId, cancellationToken);
            var interactions = effectiveType.TenLoai == "MY_PHAM"
                ? interactionService.CheckFromMatches(extResult.Ingredients)
                : [];
            var alternatives = await recommendationService.FindSaferAlternativesAsync(
                effectiveType.MaLoai, null, null, extResult.WarningLevel, userId, 4, cancellationToken);

            long? savedHistoryId = null;
            if (userId.HasValue)
            {
                savedHistoryId = await analysisService.SaveHistoryAsync(
                    userId.Value,
                    null,
                    "BARCODE",
                    $"{barcode} ({extProd.SourceCode} - {extProd.ProductName})",
                    extResult,
                    cancellationToken);
            }

            return OkResponse(MapAnalysisResponse(
                extResult,
                product: null,
                externalProduct: extSummary,
                isPersonalized: userId.HasValue,
                needsProductTypeSelection: false,
                savedHistoryId: savedHistoryId,
                dataSource: sourceInfo,
                interactions: interactions,
                alternatives: alternatives), "Phân tích mã vạch từ nguồn dữ liệu ngoài thành công.");
        }

        var needsType = effectiveType is null && !extProd.IdentityOnly && !string.IsNullOrWhiteSpace(extProd.IngredientText);
        var message = extProd.IdentityOnly || string.IsNullOrWhiteSpace(extProd.IngredientText)
            ? $"Đã nhận diện sản phẩm từ {extProd.SourceName}, nhưng nguồn này chưa có bảng thành phần để phân tích."
            : $"Đã tìm thấy sản phẩm \"{extProd.ProductName}\" từ {extProd.SourceName}, vui lòng chọn loại sản phẩm (THUC_PHAM hoặc MY_PHAM) để phân tích.";

        return OkResponse(new AnalysisResponseDto
        {
            ExternalProduct = extSummary,
            ProductTypeId = effectiveType?.MaLoai ?? 0,
            ProductTypeCode = effectiveType?.TenLoai ?? "",
            WarningLevel = "UNKNOWN",
            DataCompleteness = "PARTIAL",
            Recommendation = message,
            IsPersonalized = userId.HasValue,
            NeedsProductTypeSelection = needsType,
            DataSource = sourceInfo
        }, message);
    }

    [HttpPost("ocr")]
    public async Task<IActionResult> AnalyzeOcr([FromBody] AnalyzeOcrRequest request, CancellationToken cancellationToken)
    {
        var allTypes = await db.LoaiSanPhams.AsNoTracking().ToListAsync(cancellationToken);
        var productType = ResolveProductType(allTypes, request.ProductTypeId, request.ProductType);
        if (productType is null)
            return BadRequestError("Vui lòng chọn loại sản phẩm hợp lệ (THUC_PHAM hoặc MY_PHAM).", "INVALID_PRODUCT_TYPE");

        if (string.IsNullOrWhiteSpace(request.OcrText))
            return BadRequestError("Vui lòng nhập nội dung bảng thành phần.", "EMPTY_OCR_TEXT");

        var userId = await TryGetBearerUserIdAsync();
        var result = await analysisService.AnalyzeDetailedAsync(request.OcrText, productType.MaLoai, userId, cancellationToken);
        var interactions = productType.TenLoai == "MY_PHAM"
            ? interactionService.CheckFromMatches(result.Ingredients)
            : [];
        var alternatives = await recommendationService.FindSaferAlternativesAsync(
            productType.MaLoai, null, null, result.WarningLevel, userId, 4, cancellationToken);

        long? savedHistoryId = null;
        if (userId.HasValue)
        {
            var preview = request.OcrText.Trim();
            if (preview.Length > 4000) preview = preview[..4000];
            savedHistoryId = await analysisService.SaveHistoryAsync(
                userId.Value, null, "OCR", preview, result, cancellationToken);
        }

        return OkResponse(MapAnalysisResponse(
            result,
            product: null,
            externalProduct: null,
            isPersonalized: userId.HasValue,
            needsProductTypeSelection: false,
            savedHistoryId: savedHistoryId,
            dataSource: new DataSourceInfoDto
            {
                SourceCode = "USER_OCR",
                SourceName = "Bảng thành phần do người dùng cung cấp",
                VerificationStatus = "CHUA_XAC_MINH",
                IsExternal = false,
                IdentityOnly = false
            },
            interactions: interactions,
            alternatives: alternatives), "Phân tích bảng thành phần thành công.");
    }

    [HttpPost("interactions")]
    public IActionResult CheckInteractions([FromBody] CheckInteractionsRequest request)
    {
        var hasCodes = request.ActiveCodes is { Length: > 0 };
        if (!hasCodes && string.IsNullOrWhiteSpace(request.RoutineText))
            return BadRequestError("Hãy chọn ít nhất 2 hoạt chất hoặc nhập danh sách thành phần mỹ phẩm.", "EMPTY_INPUT");

        var warnings = interactionService.CheckFromText(request.RoutineText, request.ActiveCodes);
        var dtos = warnings.Select(x => new InteractionWarningDto
        {
            GroupA = x.GroupA,
            MatchedA = x.MatchedA,
            GroupB = x.GroupB,
            MatchedB = x.MatchedB,
            Severity = x.Severity,
            Reason = x.Reason,
            Advice = x.Advice
        }).ToList();

        return OkResponse(dtos, "Kiểm tra tương tác hoạt chất mỹ phẩm thành công.");
    }

    [HttpGet("cosmetic-actives")]
    public IActionResult GetCosmeticActives()
    {
        return OkResponse(interactionService.GetSelectableOptions(), "Lấy danh sách hoạt chất mỹ phẩm thành công.");
    }

    private static LoaiSanPham? ResolveProductType(List<LoaiSanPham> allTypes, long? productTypeId, string? productTypeCode)
    {
        if (productTypeId.HasValue)
            return allTypes.SingleOrDefault(x => x.MaLoai == productTypeId.Value);

        if (!string.IsNullOrWhiteSpace(productTypeCode))
        {
            var normalized = productTypeCode.Trim().ToUpperInvariant();
            return allTypes.SingleOrDefault(x => x.TenLoai.Equals(normalized, StringComparison.OrdinalIgnoreCase));
        }

        return null;
    }

    private static AnalysisResponseDto MapAnalysisResponse(
        DetailedAnalysisResult result,
        ProductSummaryDto? product,
        ExternalProductSummaryDto? externalProduct,
        bool isPersonalized,
        bool needsProductTypeSelection,
        long? savedHistoryId,
        DataSourceInfoDto dataSource,
        IReadOnlyList<IngredientInteractionWarning> interactions,
        IReadOnlyList<SaferAlternativeProduct> alternatives) => new()
        {
            ProductId = product?.Id,
            Product = product,
            ExternalProduct = externalProduct,
            ProductTypeId = result.ProductTypeId,
            ProductTypeCode = result.ProductTypeName,
            WarningLevel = result.WarningLevel,
            DataCompleteness = result.DataCompleteness,
            Recommendation = result.Recommendation,
            IsPersonalized = isPersonalized,
            NeedsProductTypeSelection = needsProductTypeSelection,
            SavedHistoryId = savedHistoryId,
            DataSource = dataSource,
            WarningGroups = new WarningGroupsDto
            {
                Chung = result.GeneralWarnings,
                CaNhan = result.PersonalWarnings,
                Cheo = result.CrossWarnings
            },
            Ingredients = result.Ingredients.Select(x => new AnalyzedIngredientDto
            {
                Input = x.Input,
                IngredientId = x.IngredientId,
                CanonicalName = x.CanonicalName,
                MatchType = x.MatchType,
                WarningLevel = x.WarningLevel,
                GeneralWarningLevel = x.GeneralWarningLevel,
                GeneralReasons = x.GeneralReasons,
                PersonalReasons = x.PersonalReasons,
                Sources = x.Sources
            }).ToList(),
            Interactions = interactions.Select(x => new InteractionWarningDto
            {
                GroupA = x.GroupA,
                MatchedA = x.MatchedA,
                GroupB = x.GroupB,
                MatchedB = x.MatchedB,
                Severity = x.Severity,
                Reason = x.Reason,
                Advice = x.Advice
            }).ToList(),
            SaferAlternatives = alternatives.Select(ProductsApiController.MapAlternative).ToList()
        };
}
