using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.ViewModels;

namespace webTraCuuSanPhamAnToan.Controllers;

[Authorize(Roles = "ADMIN")]
public sealed class DashboardController(AppDbContext db) : WebBaseController
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new DashboardViewModel
        {
            ProductCount = await db.SanPhams.CountAsync(cancellationToken),
            IngredientCount = await db.ThanhPhans.CountAsync(cancellationToken),
            PendingContributionCount = await db.DongGopSanPhams.CountAsync(x => x.TrangThai == "CHO_DUYET", cancellationToken),
            ScanCount = await db.LichSuQuets.CountAsync(cancellationToken),
            TopWarnings = await db.ChiTietCanhBaos.AsNoTracking()
                .Where(x => x.MucCanhBao == "RED" || x.MucCanhBao == "YELLOW")
                .GroupBy(x => x.TenNhanDien)
                .Select(group => new TopWarningViewModel { IngredientName = group.Key, Count = group.Count() })
                .OrderByDescending(x => x.Count).Take(5).ToListAsync(cancellationToken)
        };
        return View(model);
    }
}
