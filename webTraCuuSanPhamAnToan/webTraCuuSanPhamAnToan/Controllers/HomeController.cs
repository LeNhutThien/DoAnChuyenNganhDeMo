using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.ViewModels;

namespace webTraCuuSanPhamAnToan.Controllers;

[AllowAnonymous]
public sealed class HomeController(AppDbContext db) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new UserHomeViewModel
        {
            ProductCount = await db.SanPhams.CountAsync(x => x.TrangThai == "DANG_HOAT_DONG", cancellationToken),
            IngredientCount = await db.ThanhPhans.CountAsync(x => x.TrangThai == "HOAT_DONG", cancellationToken),
            RuleCount = await db.QuyTacCanhBaos.CountAsync(x => x.TrangThai == "HOAT_DONG", cancellationToken),
            ProductTypes = await db.LoaiSanPhams.AsNoTracking().OrderBy(x => x.MaLoai).ToListAsync(cancellationToken),
            FeaturedProducts = await db.SanPhams.AsNoTracking()
                .Include(x => x.LoaiSanPham)
                .Include(x => x.DanhMuc)
                .Where(x => x.TrangThai == "DANG_HOAT_DONG")
                .OrderByDescending(x => x.TrangThaiXacMinh == "DA_XAC_MINH")
                .ThenBy(x => x.TenSanPham)
                .Take(8)
                .ToListAsync(cancellationToken)
        };
        return View(model);
    }
}
