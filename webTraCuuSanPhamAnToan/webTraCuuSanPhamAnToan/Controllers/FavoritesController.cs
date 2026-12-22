using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Entities;

namespace webTraCuuSanPhamAnToan.Controllers;

[Authorize]
[Route("favorites")]
public sealed class FavoritesController(AppDbContext db) : WebBaseController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var products = await (
            from f in db.SanPhamYeuThichs.AsNoTracking()
            join p in db.SanPhams.AsNoTracking().Include(x => x.LoaiSanPham).Include(x => x.DanhMuc) on f.MaSanPham equals p.MaSanPham
            where f.MaTaiKhoan == userId && p.TrangThai == "DANG_HOAT_DONG"
            orderby f.NgayThem descending
            select p
        ).ToListAsync(cancellationToken);

        return View(products);
    }

    [HttpPost("toggle")]
    public async Task<IActionResult> Toggle(long productId, string? returnUrl, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (!await db.SanPhams.AnyAsync(x => x.MaSanPham == productId && x.TrangThai == "DANG_HOAT_DONG", cancellationToken))
            return NotFound();

        var existing = await db.SanPhamYeuThichs
            .SingleOrDefaultAsync(x => x.MaTaiKhoan == userId && x.MaSanPham == productId, cancellationToken);
        if (existing is null)
        {
            db.SanPhamYeuThichs.Add(new SanPhamYeuThich
            {
                MaTaiKhoan = userId,
                MaSanPham = productId,
                NgayThem = DateTime.UtcNow
            });
            TempData["Success"] = "Đã thêm vào danh sách yêu thích.";
        }
        else
        {
            db.SanPhamYeuThichs.Remove(existing);
            TempData["Success"] = "Đã bỏ khỏi danh sách yêu thích.";
        }

        await db.SaveChangesAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);
        return RedirectToAction(nameof(Index));
    }

    private long CurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
