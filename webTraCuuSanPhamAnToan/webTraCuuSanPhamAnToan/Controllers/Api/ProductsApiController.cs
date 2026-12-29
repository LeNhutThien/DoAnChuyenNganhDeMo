using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Api;
using webTraCuuSanPhamAnToan.Models.Entities;
using webTraCuuSanPhamAnToan.Services;

namespace webTraCuuSanPhamAnToan.Controllers.Api;

[Route("api/products")]
[AllowAnonymous]
public sealed class ProductsApiController(
    AppDbContext db,
    AnalysisService analysisService,
    CosmeticInteractionService interactionService,
    ProductRecommendationService recommendationService) : ApiControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> GetProducts(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? type = null,
        [FromQuery] long? categoryId = null,
        [FromQuery] string? q = null,
        CancellationToken cancellationToken = default)
    {
        var result = await QueryProductsAsync(page, pageSize, type, categoryId, q, cancellationToken);
        return OkResponse(result, "Lấy danh sách sản phẩm thành công.");
    }

    [HttpGet("search")]
    public async Task<IActionResult> SearchProducts(
        [FromQuery] string? q = null,
        [FromQuery] string? type = null,
        [FromQuery] long? categoryId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var result = await QueryProductsAsync(page, pageSize, type, categoryId, q, cancellationToken);
        return OkResponse(result, "Tìm kiếm sản phẩm thành công.");
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id, CancellationToken cancellationToken)
    {
        var product = await db.SanPhams.AsNoTracking()
            .Include(x => x.LoaiSanPham)
            .Include(x => x.DanhMuc)
            .SingleOrDefaultAsync(x => x.MaSanPham == id && x.TrangThai == "DANG_HOAT_DONG", cancellationToken);

        if (product is null)
            return NotFoundError("Không tìm thấy sản phẩm.", "PRODUCT_NOT_FOUND");

        var detail = await BuildProductDetailAsync(product, cancellationToken);
        return OkResponse(detail, "Lấy chi tiết sản phẩm thành công.");
    }

    [HttpGet("barcode/{code}")]
    public async Task<IActionResult> GetByBarcode(string code, CancellationToken cancellationToken)
    {
        var cleaned = code.Trim();
        if (string.IsNullOrWhiteSpace(cleaned))
            return BadRequestError("Mã vạch không được để trống.", "INVALID_BARCODE");

        var product = await db.SanPhams.AsNoTracking()
            .Include(x => x.LoaiSanPham)
            .Include(x => x.DanhMuc)
            .SingleOrDefaultAsync(x => x.MaVach == cleaned && x.TrangThai == "DANG_HOAT_DONG", cancellationToken);

        if (product is null)
            return NotFoundError($"Không tìm thấy sản phẩm với mã vạch \"{cleaned}\" trong cơ sở dữ liệu.", "PRODUCT_NOT_FOUND");

        var detail = await BuildProductDetailAsync(product, cancellationToken);
        return OkResponse(detail, "Lấy thông tin sản phẩm theo mã vạch thành công.");
    }

    [HttpGet("{id:long}/alternatives")]
    public async Task<IActionResult> GetAlternatives(
        long id,
        [FromQuery] int maxResults = 4,
        CancellationToken cancellationToken = default)
    {
        var product = await db.SanPhams.AsNoTracking()
            .Include(x => x.LoaiSanPham)
            .SingleOrDefaultAsync(x => x.MaSanPham == id && x.TrangThai == "DANG_HOAT_DONG", cancellationToken);

        if (product is null)
            return NotFoundError("Không tìm thấy sản phẩm.", "PRODUCT_NOT_FOUND");

        var userId = await TryGetBearerUserIdAsync();
        var ingredientText = await ResolveProductIngredientTextAsync(product, cancellationToken);
        var currentLevel = "UNKNOWN";
        if (!string.IsNullOrWhiteSpace(ingredientText))
        {
            var analysis = await analysisService.AnalyzeDetailedAsync(ingredientText, product.MaLoai, userId, cancellationToken);
            currentLevel = analysis.WarningLevel;
        }

        var clampedMax = Math.Clamp(maxResults, 1, 10);
        var alternatives = await recommendationService.FindSaferAlternativesAsync(
            product.MaLoai,
            product.MaDanhMuc,
            product.MaSanPham,
            currentLevel,
            userId,
            clampedMax,
            cancellationToken);

        var dtos = alternatives.Select(MapAlternative).ToList();
        return OkResponse(dtos, "Lấy danh sách sản phẩm thay thế an toàn hơn thành công.");
    }

    private async Task<PagedResult<ProductSummaryDto>> QueryProductsAsync(
        int page,
        int pageSize,
        string? type,
        long? categoryId,
        string? q,
        CancellationToken cancellationToken)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = db.SanPhams.AsNoTracking()
            .Include(x => x.LoaiSanPham)
            .Include(x => x.DanhMuc)
            .Where(x => x.TrangThai == "DANG_HOAT_DONG")
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(type))
        {
            var normalizedType = type.Trim().ToUpperInvariant();
            query = query.Where(x => x.LoaiSanPham != null && x.LoaiSanPham.TenLoai == normalizedType);
        }

        if (categoryId.HasValue)
            query = query.Where(x => x.MaDanhMuc == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(q))
        {
            var keyword = q.Trim();
            query = query.Where(x => x.TenSanPham.Contains(keyword)
                || (x.MaVach != null && x.MaVach.Contains(keyword))
                || (x.ThuongHieu != null && x.ThuongHieu.Contains(keyword)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        var items = await query
            .OrderBy(x => x.TenSanPham)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<ProductSummaryDto>
        {
            Items = items.Select(MapSummary).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        };
    }

    private async Task<ProductDetailDto> BuildProductDetailAsync(SanPham product, CancellationToken cancellationToken)
    {
        var structured = await db.SanPhamThanhPhans.AsNoTracking()
            .Include(x => x.ThanhPhan)
            .Where(x => x.MaSanPham == product.MaSanPham && x.ThanhPhan != null)
            .OrderBy(x => x.ViTri)
            .ToListAsync(cancellationToken);

        var ingredientText = !string.IsNullOrWhiteSpace(product.NguyenVanThanhPhan)
            ? product.NguyenVanThanhPhan
            : string.Join(", ", structured.Select(x => x.ThanhPhan!.TenThanhPhan));

        var userId = await TryGetBearerUserIdAsync();
        AnalysisResponseDto? analysisDto = null;
        if (!string.IsNullOrWhiteSpace(ingredientText))
        {
            var detailed = await analysisService.AnalyzeDetailedAsync(ingredientText, product.MaLoai, userId, cancellationToken);
            var interactions = product.LoaiSanPham?.TenLoai == "MY_PHAM"
                ? interactionService.CheckFromMatches(detailed.Ingredients)
                : [];
            var alternatives = await recommendationService.FindSaferAlternativesAsync(
                product.MaLoai, product.MaDanhMuc, product.MaSanPham, detailed.WarningLevel, userId, 4, cancellationToken);

            analysisDto = new AnalysisResponseDto
            {
                ProductId = product.MaSanPham,
                Product = MapSummary(product),
                ProductTypeId = detailed.ProductTypeId,
                ProductTypeCode = detailed.ProductTypeName,
                WarningLevel = detailed.WarningLevel,
                DataCompleteness = detailed.DataCompleteness,
                Recommendation = detailed.Recommendation,
                IsPersonalized = userId.HasValue,
                DataSource = new DataSourceInfoDto
                {
                    SourceCode = product.NguonDuLieu ?? "INTERNAL_DB",
                    SourceName = string.IsNullOrWhiteSpace(product.NguonDuLieu) ? "Cơ sở dữ liệu nội bộ" : product.NguonDuLieu,
                    VerificationStatus = product.TrangThaiXacMinh,
                    IsExternal = false,
                    IdentityOnly = false
                },
                WarningGroups = new WarningGroupsDto
                {
                    Chung = detailed.GeneralWarnings,
                    CaNhan = detailed.PersonalWarnings,
                    Cheo = detailed.CrossWarnings
                },
                Ingredients = detailed.Ingredients.Select(x => new AnalyzedIngredientDto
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
                SaferAlternatives = alternatives.Select(MapAlternative).ToList()
            };
        }

        var isFavorite = userId.HasValue && await db.SanPhamYeuThichs.AsNoTracking()
            .AnyAsync(x => x.MaTaiKhoan == userId.Value && x.MaSanPham == product.MaSanPham, cancellationToken);

        return new ProductDetailDto
        {
            Id = product.MaSanPham,
            Barcode = product.MaVach,
            Name = product.TenSanPham,
            ProductTypeId = product.MaLoai,
            ProductTypeCode = product.LoaiSanPham?.TenLoai ?? "",
            CategoryId = product.MaDanhMuc,
            CategoryName = product.DanhMuc?.TenDanhMuc ?? "",
            Brand = product.ThuongHieu,
            Manufacturer = product.NhaSanXuat,
            Origin = product.XuatXu,
            ImageUrl = product.HinhAnh,
            Description = product.MoTa,
            RawIngredients = product.NguyenVanThanhPhan,
            DataSource = product.NguonDuLieu,
            VerificationStatus = product.TrangThaiXacMinh,
            CreatedAt = product.NgayTao,
            UpdatedAt = product.NgayCapNhat,
            Ingredients = structured.Select(x => new ProductIngredientDto
            {
                IngredientId = x.MaThanhPhan,
                Name = x.ThanhPhan!.TenThanhPhan,
                ScientificName = x.ThanhPhan.TenKhoaHoc,
                Position = x.ViTri,
                Concentration = x.HamLuong,
                Note = x.GhiChu
            }).ToList(),
            Analysis = analysisDto,
            IsFavorite = isFavorite
        };
    }

    private async Task<string> ResolveProductIngredientTextAsync(SanPham product, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(product.NguyenVanThanhPhan))
            return product.NguyenVanThanhPhan;

        var structuredNames = await db.SanPhamThanhPhans.AsNoTracking()
            .Include(x => x.ThanhPhan)
            .Where(x => x.MaSanPham == product.MaSanPham && x.ThanhPhan != null)
            .OrderBy(x => x.ViTri)
            .Select(x => x.ThanhPhan!.TenThanhPhan)
            .ToListAsync(cancellationToken);

        return string.Join(", ", structuredNames);
    }

    internal static ProductSummaryDto MapSummary(SanPham p) => new()
    {
        Id = p.MaSanPham,
        Barcode = p.MaVach,
        Name = p.TenSanPham,
        ProductTypeId = p.MaLoai,
        ProductTypeCode = p.LoaiSanPham?.TenLoai ?? "",
        CategoryId = p.MaDanhMuc,
        CategoryName = p.DanhMuc?.TenDanhMuc ?? "",
        Brand = p.ThuongHieu,
        Origin = p.XuatXu,
        ImageUrl = p.HinhAnh,
        DataSource = p.NguonDuLieu,
        VerificationStatus = p.TrangThaiXacMinh
    };

    internal static SaferAlternativeDto MapAlternative(SaferAlternativeProduct alt) => new()
    {
        Product = MapSummary(alt.Product),
        WarningLevel = alt.WarningLevel,
        DataCompleteness = alt.DataCompleteness,
        SameCategory = alt.SameCategory,
        Summary = alt.Summary
    };
}
