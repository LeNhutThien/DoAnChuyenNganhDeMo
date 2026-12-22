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
[Route("products")]
public sealed class PublicProductsController(
    AppDbContext db,
    AnalysisService analysisService,
    CosmeticInteractionService interactionService,
    ProductRecommendationService recommendationService) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, long? productTypeId, long? categoryId, CancellationToken cancellationToken)
    {
        var query = db.SanPhams.AsNoTracking()
            .Include(x => x.LoaiSanPham)
            .Include(x => x.DanhMuc)
            .Where(x => x.TrangThai == "DANG_HOAT_DONG")
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = search.Trim();
            query = query.Where(x => x.TenSanPham.Contains(value)
                || (x.MaVach != null && x.MaVach.Contains(value))
                || (x.ThuongHieu != null && x.ThuongHieu.Contains(value)));
        }
        if (productTypeId.HasValue) query = query.Where(x => x.MaLoai == productTypeId.Value);
        if (categoryId.HasValue) query = query.Where(x => x.MaDanhMuc == categoryId.Value);

        var products = await query.OrderBy(x => x.TenSanPham).ToListAsync(cancellationToken);
        var favoriteIds = new HashSet<long>();
        var userId = TryGetUserId();
        if (userId.HasValue)
        {
            favoriteIds = (await db.SanPhamYeuThichs.AsNoTracking()
                .Where(x => x.MaTaiKhoan == userId.Value)
                .Select(x => x.MaSanPham)
                .ToListAsync(cancellationToken)).ToHashSet();
        }

        var categoryQuery = db.DanhMucs.AsNoTracking();
        if (productTypeId.HasValue) categoryQuery = categoryQuery.Where(x => x.MaLoai == productTypeId.Value);

        var model = new UserProductListViewModel
        {
            Search = search,
            ProductTypeId = productTypeId,
            CategoryId = categoryId,
            Products = products,
            FavoriteIds = favoriteIds,
            ProductTypes = await db.LoaiSanPhams.AsNoTracking().OrderBy(x => x.TenLoai)
                .Select(x => new SelectListItem(x.TenLoai == "THUC_PHAM" ? "Thực phẩm" : x.TenLoai == "MY_PHAM" ? "Mỹ phẩm" : x.TenLoai, x.MaLoai.ToString(), productTypeId == x.MaLoai))
                .ToListAsync(cancellationToken),
            Categories = await categoryQuery.OrderBy(x => x.TenDanhMuc)
                .Select(x => new SelectListItem(x.TenDanhMuc, x.MaDanhMuc.ToString(), categoryId == x.MaDanhMuc))
                .ToListAsync(cancellationToken)
        };
        return View("~/Views/UserProducts/Index.cshtml", model);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Detail(long id, CancellationToken cancellationToken)
    {
        var product = await db.SanPhams.AsNoTracking()
            .Include(x => x.LoaiSanPham)
            .Include(x => x.DanhMuc)
            .SingleOrDefaultAsync(x => x.MaSanPham == id && x.TrangThai == "DANG_HOAT_DONG", cancellationToken);
        if (product is null) return NotFound();

        var structured = await db.SanPhamThanhPhans.AsNoTracking()
            .Include(x => x.ThanhPhan)
            .Where(x => x.MaSanPham == id)
            .OrderBy(x => x.ViTri)
            .ToListAsync(cancellationToken);

        var ingredientText = !string.IsNullOrWhiteSpace(product.NguyenVanThanhPhan)
            ? product.NguyenVanThanhPhan
            : string.Join(", ", structured.Where(x => x.ThanhPhan != null).Select(x => x.ThanhPhan!.TenThanhPhan));

        var userId = TryGetUserId();
        var analysis = string.IsNullOrWhiteSpace(ingredientText)
            ? null
            : await analysisService.AnalyzeDetailedAsync(ingredientText, product.MaLoai, userId, cancellationToken);

        var isCosmetic = product.LoaiSanPham?.TenLoai == "MY_PHAM";
        var interactions = isCosmetic && analysis is not null
            ? interactionService.CheckFromMatches(analysis.Ingredients)
            : [];

        var alternatives = await recommendationService.FindSaferAlternativesAsync(
            product.MaLoai,
            product.MaDanhMuc,
            product.MaSanPham,
            analysis?.WarningLevel ?? "UNKNOWN",
            userId,
            maxResults: 4,
            cancellationToken: cancellationToken);

        var isFavorite = userId.HasValue && await db.SanPhamYeuThichs.AsNoTracking()
            .AnyAsync(x => x.MaTaiKhoan == userId.Value && x.MaSanPham == id, cancellationToken);

        var model = new UserProductDetailViewModel
        {
            Product = product,
            StructuredIngredients = structured,
            Analysis = analysis,
            Interactions = interactions,
            SaferAlternatives = alternatives,
            IsFavorite = isFavorite,
            IsPersonalized = userId.HasValue
        };
        return View("~/Views/UserProducts/Detail.cshtml", model);
    }

    private long? TryGetUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.TryParse(raw, out var id) ? id : null;
    }
}
