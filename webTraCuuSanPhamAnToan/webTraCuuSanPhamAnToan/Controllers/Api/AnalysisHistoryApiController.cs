using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Api;

namespace webTraCuuSanPhamAnToan.Controllers.Api;

[Route("api/analysis/history")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class AnalysisHistoryApiController(AppDbContext db) : ApiControllerBase
{
    [HttpGet("")]
    public async Task<IActionResult> GetHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var userId = CurrentUserId();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var baseQuery =
            from h in db.LichSuQuets.AsNoTracking()
            where h.MaTaiKhoan == userId
            join r in db.KetQuaPhanTichs.AsNoTracking() on h.MaLichSu equals r.MaLichSu into rg
            from r in rg.DefaultIfEmpty()
            join p in db.SanPhams.AsNoTracking() on h.MaSanPham equals p.MaSanPham into pg
            from p in pg.DefaultIfEmpty()
            orderby h.NgayQuet descending
            select new ScanHistorySummaryDto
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
            };

        var totalCount = await baseQuery.CountAsync(cancellationToken);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);
        var items = await baseQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return OkResponse(new PagedResult<ScanHistorySummaryDto>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        }, "Lấy lịch sử phân tích thành công.");
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetDetail(long id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var history = await db.LichSuQuets.AsNoTracking()
            .SingleOrDefaultAsync(x => x.MaLichSu == id, cancellationToken);

        if (history is null)
            return NotFoundError("Không tìm thấy mục lịch sử phân tích.", "HISTORY_NOT_FOUND");
        if (history.MaTaiKhoan != userId)
            return ForbiddenError("Bạn không có quyền xem lịch sử của người dùng khác.", "FORBIDDEN");

        var product = history.MaSanPham.HasValue
            ? await db.SanPhams.AsNoTracking()
                .Include(x => x.LoaiSanPham)
                .Include(x => x.DanhMuc)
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
                .Select(x => new WarningDetailDto
                {
                    Id = x.MaChiTiet,
                    IngredientId = x.MaThanhPhan,
                    DetectedName = x.TenNhanDien,
                    WarningLevel = x.MucCanhBao,
                    Reason = x.LyDo,
                    Source = x.NguonCanhBao,
                    WarningGroup = x.LoaiCanhBao
                })
                .ToListAsync(cancellationToken);

        var dto = new ScanHistoryDetailDto
        {
            HistoryId = history.MaLichSu,
            ProductId = history.MaSanPham,
            Product = product is null ? null : ProductsApiController.MapSummary(product),
            ScanType = history.LoaiQuet,
            ScanValue = history.GiaTriQuet,
            ScannedAt = history.NgayQuet,
            WarningLevel = result?.MucTongQuan ?? "UNKNOWN",
            DataCompleteness = result?.DoDayDu ?? "PARTIAL",
            TotalIngredients = result?.TongSoThanhPhan ?? 0,
            UnknownIngredients = result?.SoThanhPhanChuaBiet ?? 0,
            Conclusion = result?.KetLuan,
            AnalyzedAt = result?.NgayPhanTich,
            Warnings = warnings
        };

        return OkResponse(dto, "Lấy chi tiết lịch sử phân tích thành công.");
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> DeleteItem(long id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var history = await db.LichSuQuets
            .SingleOrDefaultAsync(x => x.MaLichSu == id, cancellationToken);

        if (history is null)
            return NotFoundError("Không tìm thấy mục lịch sử phân tích.", "HISTORY_NOT_FOUND");
        if (history.MaTaiKhoan != userId)
            return ForbiddenError("Bạn không có quyền xóa lịch sử của người dùng khác.", "FORBIDDEN");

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

        return OkResponse(new { deleted = true, historyId = id }, "Đã xóa mục lịch sử phân tích.");
    }

    [HttpDelete("")]
    public async Task<IActionResult> ClearAll(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var histories = await db.LichSuQuets.Where(x => x.MaTaiKhoan == userId).ToListAsync(cancellationToken);
        if (histories.Count == 0)
            return OkResponse(new { deletedCount = 0 }, "Lịch sử phân tích hiện đã trống.");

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

        return OkResponse(new { deletedCount = histories.Count }, "Đã xóa toàn bộ lịch sử phân tích cá nhân.");
    }
}
