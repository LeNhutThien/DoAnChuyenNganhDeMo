using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Api;
using webTraCuuSanPhamAnToan.Models.Entities;
using webTraCuuSanPhamAnToan.Services;

namespace webTraCuuSanPhamAnToan.Controllers.Api;

[Route("api/users")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class UsersApiController(AppDbContext db, JwtTokenService jwtTokenService) : ApiControllerBase
{
    [HttpGet("health-profile")]
    public async Task<IActionResult> GetHealthProfile(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var account = await db.TaiKhoans.AsNoTracking()
            .SingleOrDefaultAsync(x => x.MaTaiKhoan == userId, cancellationToken);
        if (account is null)
            return NotFoundError("Không tìm thấy tài khoản.", "USER_NOT_FOUND");

        var profile = await db.HoSoNguoiDungs.AsNoTracking()
            .SingleOrDefaultAsync(x => x.MaTaiKhoan == userId, cancellationToken);

        return OkResponse(MapHealthProfile(account, profile), "Lấy hồ sơ sức khỏe thành công.");
    }

    [HttpPut("health-profile")]
    public async Task<IActionResult> UpdateHealthProfile([FromBody] UpdateHealthProfileRequest request, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var account = await db.TaiKhoans.SingleOrDefaultAsync(x => x.MaTaiKhoan == userId, cancellationToken);
        if (account is null)
            return NotFoundError("Không tìm thấy tài khoản.", "USER_NOT_FOUND");

        if (!string.IsNullOrWhiteSpace(request.FullName))
            account.HoTen = request.FullName.Trim();
        if (request.PhoneNumber is not null)
            account.SoDienThoai = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

        var profile = await db.HoSoNguoiDungs.SingleOrDefaultAsync(x => x.MaTaiKhoan == userId, cancellationToken);
        if (profile is null)
        {
            profile = new HoSoNguoiDung { MaTaiKhoan = userId };
            db.HoSoNguoiDungs.Add(profile);
        }

        profile.NgaySinh = request.NgaySinh;
        profile.GioiTinh = string.IsNullOrWhiteSpace(request.GioiTinh) ? null : request.GioiTinh.Trim();
        profile.LoaiDa = string.IsNullOrWhiteSpace(request.LoaiDa) ? null : request.LoaiDa.Trim();
        profile.GhiChu = string.IsNullOrWhiteSpace(request.GhiChu) ? null : request.GhiChu.Trim();

        await db.SaveChangesAsync(cancellationToken);

        return OkResponse(MapHealthProfile(account, profile), "Cập nhật hồ sơ sức khỏe thành công.");
    }

    [HttpGet("watch-groups")]
    public async Task<IActionResult> GetWatchGroups(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var items = await LoadWatchGroupsAsync(userId, cancellationToken);
        return OkResponse(items, "Lấy danh sách nhóm đối tượng cần chú ý thành công.");
    }

    [HttpPut("watch-groups")]
    public async Task<IActionResult> UpdateWatchGroups([FromBody] UpdateWatchGroupsRequest request, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var requestedCodes = (request.Codes ?? [])
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim().ToUpperInvariant())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var allTargets = await db.DoiTuongCanhBaos.AsNoTracking().ToListAsync(cancellationToken);
        var codeToId = allTargets.ToDictionary(x => x.MaCode.ToUpperInvariant(), x => x.MaDoiTuong, StringComparer.OrdinalIgnoreCase);

        var invalidCodes = requestedCodes.Where(code => !codeToId.ContainsKey(code)).ToList();
        if (invalidCodes.Count > 0)
        {
            return BadRequestError(
                $"Mã đối tượng cảnh báo không hợp lệ: {string.Join(", ", invalidCodes)}.",
                "INVALID_WATCH_GROUP_CODE",
                new { invalidCodes });
        }

        var desiredIds = requestedCodes.Select(code => codeToId[code]).ToHashSet();
        var existing = await db.NguoiDungDoiTuongs
            .Where(x => x.MaTaiKhoan == userId)
            .ToListAsync(cancellationToken);

        db.NguoiDungDoiTuongs.RemoveRange(existing.Where(x => !desiredIds.Contains(x.MaDoiTuong)));

        var existingIds = existing.Select(x => x.MaDoiTuong).ToHashSet();
        foreach (var targetId in desiredIds.Where(id => !existingIds.Contains(id)))
        {
            db.NguoiDungDoiTuongs.Add(new NguoiDungDoiTuong
            {
                MaTaiKhoan = userId,
                MaDoiTuong = targetId
            });
        }

        await db.SaveChangesAsync(cancellationToken);
        var updated = await LoadWatchGroupsAsync(userId, cancellationToken);
        return OkResponse(updated, "Cập nhật nhóm đối tượng cần chú ý thành công.");
    }

    [HttpGet("allergies")]
    public async Task<IActionResult> GetAllergies(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var items = await (
            from ua in db.NguoiDungDiUngs.AsNoTracking()
            join a in db.DiUngs.AsNoTracking() on ua.MaDiUng equals a.MaDiUng
            where ua.MaTaiKhoan == userId
            orderby a.TenDiUng
            select new UserAllergyDto
            {
                Id = ua.MaNguoiDungDiUng,
                AllergyId = a.MaDiUng,
                AllergyName = a.TenDiUng,
                Severity = ua.MucDo,
                Note = ua.GhiChu
            }).ToListAsync(cancellationToken);

        return OkResponse(items, "Lấy danh sách dị ứng cá nhân thành công.");
    }

    [HttpPost("allergies")]
    public async Task<IActionResult> AddAllergy([FromBody] AddAllergyRequest request, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var allergy = await db.DiUngs.AsNoTracking()
            .SingleOrDefaultAsync(x => x.MaDiUng == request.AllergyId, cancellationToken);
        if (allergy is null)
            return NotFoundError("Không tìm thấy nhóm dị ứng.", "ALLERGY_NOT_FOUND");

        var existing = await db.NguoiDungDiUngs
            .SingleOrDefaultAsync(x => x.MaTaiKhoan == userId && x.MaDiUng == request.AllergyId, cancellationToken);

        var isCreated = existing is null;
        if (existing is null)
        {
            existing = new NguoiDungDiUng
            {
                MaTaiKhoan = userId,
                MaDiUng = request.AllergyId,
                MucDo = string.IsNullOrWhiteSpace(request.Severity) ? "TRUNG_BINH" : request.Severity.Trim(),
                GhiChu = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim()
            };
            db.NguoiDungDiUngs.Add(existing);
        }
        else
        {
            existing.MucDo = string.IsNullOrWhiteSpace(request.Severity) ? existing.MucDo : request.Severity.Trim();
            existing.GhiChu = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        }

        await db.SaveChangesAsync(cancellationToken);

        var dto = new UserAllergyDto
        {
            Id = existing.MaNguoiDungDiUng,
            AllergyId = allergy.MaDiUng,
            AllergyName = allergy.TenDiUng,
            Severity = existing.MucDo,
            Note = existing.GhiChu
        };

        return isCreated
            ? CreatedResponse(dto, "Đã thêm dị ứng vào hồ sơ.")
            : OkResponse(dto, "Đã cập nhật thông tin dị ứng.");
    }

    [HttpDelete("allergies/{id:long}")]
    public async Task<IActionResult> DeleteAllergy(long id, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();

        var byRecordId = await db.NguoiDungDiUngs
            .SingleOrDefaultAsync(x => x.MaNguoiDungDiUng == id, cancellationToken);
        if (byRecordId is not null)
        {
            if (byRecordId.MaTaiKhoan != userId)
                return ForbiddenError("Bạn không có quyền xóa dị ứng của tài khoản khác.", "FORBIDDEN");

            db.NguoiDungDiUngs.Remove(byRecordId);
            await db.SaveChangesAsync(cancellationToken);
            return OkResponse(new { deleted = true, id }, "Đã xóa dị ứng khỏi hồ sơ.");
        }

        var byAllergyId = await db.NguoiDungDiUngs
            .SingleOrDefaultAsync(x => x.MaTaiKhoan == userId && x.MaDiUng == id, cancellationToken);
        if (byAllergyId is null)
            return NotFoundError("Không tìm thấy dị ứng trong hồ sơ của bạn.", "USER_ALLERGY_NOT_FOUND");

        db.NguoiDungDiUngs.Remove(byAllergyId);
        await db.SaveChangesAsync(cancellationToken);
        return OkResponse(new { deleted = true, id }, "Đã xóa dị ứng khỏi hồ sơ.");
    }

    [HttpDelete("me")]
    public async Task<IActionResult> DeleteMe([FromBody] DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var account = await db.TaiKhoans.Include(x => x.VaiTro)
            .SingleOrDefaultAsync(x => x.MaTaiKhoan == userId, cancellationToken);
        if (account is null)
            return NotFoundError("Không tìm thấy tài khoản.", "USER_NOT_FOUND");

        if (!BCrypt.Net.BCrypt.Verify(request.ConfirmPassword, account.MatKhau))
            return BadRequestError("Mật khẩu xác nhận không chính xác.", "INVALID_PASSWORD");

        if (account.VaiTro?.TenVaiTro == "ADMIN")
        {
            var activeAdmins = await db.TaiKhoans.CountAsync(
                x => x.TrangThai == "HOAT_DONG" && x.VaiTro != null && x.VaiTro.TenVaiTro == "ADMIN",
                cancellationToken);
            if (activeAdmins <= 1)
                return BadRequestError("Không thể xóa tài khoản Admin hoạt động cuối cùng.", "LAST_ADMIN_PROTECTED");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        db.NguoiDungDiUngs.RemoveRange(await db.NguoiDungDiUngs.Where(x => x.MaTaiKhoan == userId).ToListAsync(cancellationToken));
        db.NguoiDungDoiTuongs.RemoveRange(await db.NguoiDungDoiTuongs.Where(x => x.MaTaiKhoan == userId).ToListAsync(cancellationToken));
        db.SanPhamYeuThichs.RemoveRange(await db.SanPhamYeuThichs.Where(x => x.MaTaiKhoan == userId).ToListAsync(cancellationToken));
        db.HoSoNguoiDungs.RemoveRange(await db.HoSoNguoiDungs.Where(x => x.MaTaiKhoan == userId).ToListAsync(cancellationToken));

        var histories = await db.LichSuQuets.Where(x => x.MaTaiKhoan == userId).ToListAsync(cancellationToken);
        if (histories.Count > 0)
        {
            var historyIds = histories.Select(x => x.MaLichSu).ToList();
            var results = await db.KetQuaPhanTichs.Where(x => historyIds.Contains(x.MaLichSu)).ToListAsync(cancellationToken);
            if (results.Count > 0)
            {
                var resultIds = results.Select(x => x.MaKetQua).ToList();
                db.ChiTietCanhBaos.RemoveRange(await db.ChiTietCanhBaos.Where(x => resultIds.Contains(x.MaKetQua)).ToListAsync(cancellationToken));
                db.KetQuaPhanTichs.RemoveRange(results);
            }
            db.LichSuQuets.RemoveRange(histories);
        }

        var hasSharedRefs = await db.DongGopSanPhams.AnyAsync(x => x.MaTaiKhoan == userId, cancellationToken)
            || await db.KiemDuyets.AnyAsync(x => x.MaAdmin == userId, cancellationToken);
        if (hasSharedRefs)
        {
            account.HoTen = "Người dùng đã xóa";
            account.Email = $"deleted_{account.MaTaiKhoan}_{Guid.NewGuid():N}@deleted.local";
            account.SoDienThoai = null;
            account.MatKhau = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString("N"));
            account.TrangThai = "BI_KHOA";
        }
        else
        {
            db.TaiKhoans.Remove(account);
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        var jti = User.FindFirstValue(JwtRegisteredClaimNames.Jti);
        var expRaw = User.FindFirstValue(JwtRegisteredClaimNames.Exp);
        DateTime? expiresAt = long.TryParse(expRaw, out var expSeconds)
            ? DateTimeOffset.FromUnixTimeSeconds(expSeconds).UtcDateTime
            : null;
        if (!string.IsNullOrWhiteSpace(jti))
            jwtTokenService.RevokeToken(jti, expiresAt);

        return OkResponse(new { deleted = true }, "Đã xóa tài khoản và dữ liệu cá nhân thành công.");
    }

    private async Task<IReadOnlyList<WatchGroupDto>> LoadWatchGroupsAsync(long userId, CancellationToken cancellationToken)
    {
        var selectedIds = (await db.NguoiDungDoiTuongs.AsNoTracking()
            .Where(x => x.MaTaiKhoan == userId)
            .Select(x => x.MaDoiTuong)
            .ToListAsync(cancellationToken)).ToHashSet();

        return await db.DoiTuongCanhBaos.AsNoTracking()
            .OrderBy(x => x.LoaiDoiTuong)
            .ThenBy(x => x.TenDoiTuong)
            .Select(x => new WatchGroupDto
            {
                TargetId = x.MaDoiTuong,
                Code = x.MaCode,
                Name = x.TenDoiTuong,
                Type = x.LoaiDoiTuong,
                Description = x.MoTa,
                IsSelected = selectedIds.Contains(x.MaDoiTuong)
            })
            .ToListAsync(cancellationToken);
    }

    private static HealthProfileDto MapHealthProfile(TaiKhoan account, HoSoNguoiDung? profile) => new()
    {
        UserId = account.MaTaiKhoan,
        FullName = account.HoTen,
        Email = account.Email,
        PhoneNumber = account.SoDienThoai,
        NgaySinh = profile?.NgaySinh,
        GioiTinh = profile?.GioiTinh,
        LoaiDa = profile?.LoaiDa,
        GhiChu = profile?.GhiChu
    };
}
