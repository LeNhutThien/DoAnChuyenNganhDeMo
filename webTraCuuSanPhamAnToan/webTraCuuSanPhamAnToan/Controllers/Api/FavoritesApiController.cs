using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Api;
using webTraCuuSanPhamAnToan.Models.Entities;

namespace webTraCuuSanPhamAnToan.Controllers.Api;

[Route("api/favorites")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class FavoritesApiController(AppDbContext db) : ApiControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> GetFavorites(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var items = await (
            from f in db.SanPhamYeuThichs.AsNoTracking()
            join p in db.SanPhams.AsNoTracking().Include(x => x.LoaiSanPham).Include(x => x.DanhMuc)
                on f.MaSanPham equals p.MaSanPham
            where f.MaTaiKhoan == userId && p.TrangThai == "DANG_HOAT_DONG"
            orderby f.NgayThem descending
            select new { f.MaYeuThich, f.NgayThem, Product = p }
        ).ToListAsync(cancellationToken);

        var dtos = items.Select(x => new FavoriteItemDto
        {
            FavoriteId = x.MaYeuThich,
            AddedAt = x.NgayThem,
            Product = ProductsApiController.MapSummary(x.Product)
        }).ToList();

        return OkResponse(dtos, "Lấy danh sách sản phẩm yêu thích thành công.");
    }

    [HttpPost("")]
    public async Task<IActionResult> AddFavorite([FromBody] AddFavoriteRequest request, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var product = await db.SanPhams.AsNoTracking()
            .Include(x => x.LoaiSanPham)
            .Include(x => x.DanhMuc)
            .SingleOrDefaultAsync(x => x.MaSanPham == request.ProductId && x.TrangThai == "DANG_HOAT_DONG", cancellationToken);

        if (product is null)
            return NotFoundError("Không tìm thấy sản phẩm.", "PRODUCT_NOT_FOUND");

        var exists = await db.SanPhamYeuThichs.AsNoTracking()
            .AnyAsync(x => x.MaTaiKhoan == userId && x.MaSanPham == request.ProductId, cancellationToken);
        if (exists)
            return ConflictError("Sản phẩm này đã có trong danh sách yêu thích.", "ALREADY_FAVORITED");

        var entity = new SanPhamYeuThich
        {
            MaTaiKhoan = userId,
            MaSanPham = request.ProductId,
            NgayThem = DateTime.UtcNow
        };
        db.SanPhamYeuThichs.Add(entity);
        await db.SaveChangesAsync(cancellationToken);

        return CreatedResponse(new FavoriteItemDto
        {
            FavoriteId = entity.MaYeuThich,
            AddedAt = entity.NgayThem,
            Product = ProductsApiController.MapSummary(product)
        }, "Đã thêm sản phẩm vào danh sách yêu thích.");
    }

    [HttpDelete("{productId:long}")]
    public async Task<IActionResult> RemoveFavorite(long productId, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var item = await db.SanPhamYeuThichs
            .SingleOrDefaultAsync(x => x.MaTaiKhoan == userId && x.MaSanPham == productId, cancellationToken);

        if (item is null)
            return NotFoundError("Sản phẩm không có trong danh sách yêu thích.", "FAVORITE_NOT_FOUND");

        db.SanPhamYeuThichs.Remove(item);
        await db.SaveChangesAsync(cancellationToken);

        return OkResponse(new { deleted = true, productId }, "Đã xóa sản phẩm khỏi danh sách yêu thích.");
    }
}
