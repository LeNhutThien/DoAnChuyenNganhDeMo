using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.ViewModels;

namespace webTraCuuSanPhamAnToan.Controllers;

[Authorize]
[Route("history")]
public sealed class HistoryController(AppDbContext db) : WebBaseController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var items = await (
            from h in db.LichSuQuets.AsNoTracking()
            where h.MaTaiKhoan == userId
            join r in db.KetQuaPhanTichs.AsNoTracking() on h.MaLichSu equals r.MaLichSu into rg
            from r in rg.DefaultIfEmpty()
            join p in db.SanPhams.AsNoTracking() on h.MaSanPham equals p.MaSanPham into pg
            from p in pg.DefaultIfEmpty()
            orderby h.NgayQuet descending
            select new ScanHistoryItemViewModel
            {
                HistoryId = h.MaLichSu,
                ProductId = h.MaSanPham,
                ProductName = p != null ? p.TenSanPham : null,
                ScanType = h.LoaiQuet,
                ScanValue = h.GiaTriQuet,
                ScannedAt = h.NgayQuet,
                WarningLevel = r != null ? r.MucTongQuan : "UNKNOWN",
                DataCompleteness = r != null ? r.DoDayDu : "PARTIAL",
                TotalIngredients = r != null ? r.TongSoThanhPhan : 0,
                UnknownIngredients = r != null ? r.SoThanhPhanChuaBiet : 0
            }).ToListAsync(cancellationToken);

        return View(items);
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Detail(long id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var history = await db.LichSuQuets.AsNoTracking()
            .SingleOrDefaultAsync(x => x.MaLichSu == id && x.MaTaiKhoan == userId, cancellationToken);
        if (history is null) return NotFound();

        var product = history.MaSanPham.HasValue
            ? await db.SanPhams.AsNoTracking().Include(x => x.LoaiSanPham).Include(x => x.DanhMuc)
                .SingleOrDefaultAsync(x => x.MaSanPham == history.MaSanPham.Value, cancellationToken)
            : null;
        var result = await db.KetQuaPhanTichs.AsNoTracking()
            .FirstOrDefaultAsync(x => x.MaLichSu == id, cancellationToken);
        var warnings = result is null
            ? []
            : await db.ChiTietCanhBaos.AsNoTracking()
                .Where(x => x.MaKetQua == result.MaKetQua)
                .OrderBy(x => x.LoaiCanhBao == "CA_NHAN" ? 0 : x.LoaiCanhBao == "CHUNG" ? 1 : 2)
                .ThenBy(x => x.TenNhanDien)
                .ToListAsync(cancellationToken);

        return View(new ScanHistoryDetailViewModel
        {
            History = history,
            Product = product,
            Result = result,
            Warnings = warnings
        });
    }

    [HttpPost("{id:long}/delete")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var history = await db.LichSuQuets
            .SingleOrDefaultAsync(x => x.MaLichSu == id && x.MaTaiKhoan == userId, cancellationToken);
        if (history is null) return NotFound();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var results = await db.KetQuaPhanTichs.Where(x => x.MaLichSu == id).ToListAsync(cancellationToken);
        if (results.Count > 0)
        {
            var resultIds = results.Select(x => x.MaKetQua).ToList();
            db.ChiTietCanhBaos.RemoveRange(await db.ChiTietCanhBaos.Where(x => resultIds.Contains(x.MaKetQua)).ToListAsync(cancellationToken));
            db.KetQuaPhanTichs.RemoveRange(results);
        }
        db.LichSuQuets.Remove(history);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        TempData["Success"] = "Đã xóa mục lịch sử quét.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("clear")]
    public async Task<IActionResult> ClearAll(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var histories = await db.LichSuQuets.Where(x => x.MaTaiKhoan == userId).ToListAsync(cancellationToken);
        if (histories.Count == 0)
        {
            TempData["Success"] = "Lịch sử quét hiện đã trống.";
            return RedirectToAction(nameof(Index));
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var historyIds = histories.Select(x => x.MaLichSu).ToList();
        var results = await db.KetQuaPhanTichs.Where(x => historyIds.Contains(x.MaLichSu)).ToListAsync(cancellationToken);
        if (results.Count > 0)
        {
            var resultIds = results.Select(x => x.MaKetQua).ToList();
            db.ChiTietCanhBaos.RemoveRange(await db.ChiTietCanhBaos.Where(x => resultIds.Contains(x.MaKetQua)).ToListAsync(cancellationToken));
            db.KetQuaPhanTichs.RemoveRange(results);
        }
        db.LichSuQuets.RemoveRange(histories);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        TempData["Success"] = "Đã xóa toàn bộ lịch sử quét cá nhân.";
        return RedirectToAction(nameof(Index));
    }

    private long CurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
