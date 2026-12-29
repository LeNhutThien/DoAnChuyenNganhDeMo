using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Api;

namespace webTraCuuSanPhamAnToan.Controllers.Api;

[Route("api")]
[AllowAnonymous]
public sealed class CategoriesApiController(AppDbContext db) : ApiControllerBase
{
    [HttpGet("categories")]
    public async Task<IActionResult> GetCategories(
        [FromQuery] string? type = null,
        [FromQuery] long? productTypeId = null,
        CancellationToken cancellationToken = default)
    {
        var query = db.DanhMucs.AsNoTracking()
            .Include(x => x.LoaiSanPham)
            .AsQueryable();

        if (productTypeId.HasValue)
            query = query.Where(x => x.MaLoai == productTypeId.Value);

        if (!string.IsNullOrWhiteSpace(type))
        {
            var normalized = type.Trim().ToUpperInvariant();
            query = query.Where(x => x.LoaiSanPham != null && x.LoaiSanPham.TenLoai == normalized);
        }

        var items = await query
            .OrderBy(x => x.MaLoai)
            .ThenBy(x => x.TenDanhMuc)
            .Select(x => new CategoryDto
            {
                Id = x.MaDanhMuc,
                ProductTypeId = x.MaLoai,
                ProductTypeCode = x.LoaiSanPham != null ? x.LoaiSanPham.TenLoai : "",
                Name = x.TenDanhMuc,
                Description = x.MoTa
            })
            .ToListAsync(cancellationToken);

        return OkResponse(items, "Lấy danh sách danh mục thành công.");
    }

    [HttpGet("product-types")]
    public async Task<IActionResult> GetProductTypes(CancellationToken cancellationToken)
    {
        var items = await db.LoaiSanPhams.AsNoTracking()
            .OrderBy(x => x.MaLoai)
            .Select(x => new ProductTypeDto
            {
                Id = x.MaLoai,
                Code = x.TenLoai,
                Name = x.TenLoai == "THUC_PHAM" ? "Thực phẩm" : x.TenLoai == "MY_PHAM" ? "Mỹ phẩm" : x.TenLoai,
                Description = x.MoTa
            })
            .ToListAsync(cancellationToken);

        return OkResponse(items, "Lấy danh sách loại sản phẩm thành công.");
    }

    [HttpGet("allergies")]
    public async Task<IActionResult> GetAllergyCatalog(CancellationToken cancellationToken)
    {
        var items = await db.DiUngs.AsNoTracking()
            .OrderBy(x => x.TenDiUng)
            .Select(x => new AllergyCatalogDto
            {
                AllergyId = x.MaDiUng,
                Name = x.TenDiUng,
                Description = x.MoTa
            })
            .ToListAsync(cancellationToken);

        return OkResponse(items, "Lấy danh mục dị ứng thành công.");
    }
}
