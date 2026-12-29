using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Entities;
using webTraCuuSanPhamAnToan.Models.ViewModels;

namespace webTraCuuSanPhamAnToan.Controllers;

[Authorize]
[Route("account")]
public sealed class ProfileController(AppDbContext db) : WebBaseController
{
    [HttpGet("profile")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var model = await LoadProfileModelAsync(userId, cancellationToken);
        if (model is null) return RedirectToAction("Login", "Auth");
        return View(model);
    }

    [HttpPost("profile")]
    public async Task<IActionResult> UpdateProfile(UserProfileViewModel input, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var account = await db.TaiKhoans.SingleOrDefaultAsync(x => x.MaTaiKhoan == userId, cancellationToken);
        if (account is null) return NotFound();

        if (string.IsNullOrWhiteSpace(input.FullName))
            ModelState.AddModelError(nameof(input.FullName), "Vui lòng nhập họ tên.");

        if (!ModelState.IsValid)
        {
            var reload = await LoadProfileModelAsync(userId, cancellationToken);
            if (reload is null) return NotFound();
            reload.FullName = input.FullName;
            reload.PhoneNumber = input.PhoneNumber;
            reload.DateOfBirth = input.DateOfBirth;
            reload.Gender = input.Gender;
            reload.SkinType = input.SkinType;
            reload.Note = input.Note;
            return View("Index", reload);
        }

        account.HoTen = input.FullName.Trim();
        account.SoDienThoai = string.IsNullOrWhiteSpace(input.PhoneNumber) ? null : input.PhoneNumber.Trim();

        var profile = await db.HoSoNguoiDungs.SingleOrDefaultAsync(x => x.MaTaiKhoan == userId, cancellationToken);
        if (profile is null)
        {
            profile = new HoSoNguoiDung { MaTaiKhoan = userId };
            db.HoSoNguoiDungs.Add(profile);
        }
        profile.NgaySinh = input.DateOfBirth;
        profile.GioiTinh = string.IsNullOrWhiteSpace(input.Gender) ? null : input.Gender.Trim();
        profile.LoaiDa = string.IsNullOrWhiteSpace(input.SkinType) ? null : input.SkinType.Trim();
        profile.GhiChu = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();

        await db.SaveChangesAsync(cancellationToken);

        // Refresh name claim in session cookie while preserving IsPersistent
        var authResult = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        var isPersistent = authResult.Properties?.IsPersistent ?? false;
        var roleName = User.FindFirstValue(ClaimTypes.Role) ?? "USER";
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.MaTaiKhoan.ToString()),
            new(ClaimTypes.Name, account.HoTen),
            new(ClaimTypes.Email, account.Email),
            new(ClaimTypes.Role, roleName)
        };
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties { IsPersistent = isPersistent, AllowRefresh = true });

        TempData["Success"] = "Đã cập nhật hồ sơ cá nhân.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("password")]
    public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var account = await db.TaiKhoans.SingleOrDefaultAsync(x => x.MaTaiKhoan == userId, cancellationToken);
        if (account is null) return NotFound();

        if (string.IsNullOrEmpty(currentPassword) || !BCrypt.Net.BCrypt.Verify(currentPassword, account.MatKhau))
        {
            TempData["Error"] = "Mật khẩu hiện tại không chính xác.";
            return RedirectToAction(nameof(Index));
        }
        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
        {
            TempData["Error"] = "Mật khẩu mới cần tối thiểu 6 ký tự.";
            return RedirectToAction(nameof(Index));
        }
        if (newPassword != confirmPassword)
        {
            TempData["Error"] = "Mật khẩu xác nhận không khớp.";
            return RedirectToAction(nameof(Index));
        }

        account.MatKhau = BCrypt.Net.BCrypt.HashPassword(newPassword);
        await db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã đổi mật khẩu thành công.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("allergies")]
    public async Task<IActionResult> AddAllergy(long allergyId, string? severity, string? note, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        if (!await db.DiUngs.AnyAsync(x => x.MaDiUng == allergyId, cancellationToken))
        {
            TempData["Error"] = "Nhóm dị ứng không hợp lệ.";
            return RedirectToAction(nameof(Index));
        }

        var existing = await db.NguoiDungDiUngs.SingleOrDefaultAsync(x => x.MaTaiKhoan == userId && x.MaDiUng == allergyId, cancellationToken);
        if (existing is null)
        {
            db.NguoiDungDiUngs.Add(new NguoiDungDiUng
            {
                MaTaiKhoan = userId,
                MaDiUng = allergyId,
                MucDo = string.IsNullOrWhiteSpace(severity) ? "TRUNG_BINH" : severity.Trim(),
                GhiChu = string.IsNullOrWhiteSpace(note) ? null : note.Trim()
            });
            TempData["Success"] = "Đã thêm dị ứng vào hồ sơ.";
        }
        else
        {
            existing.MucDo = string.IsNullOrWhiteSpace(severity) ? existing.MucDo : severity.Trim();
            existing.GhiChu = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
            TempData["Success"] = "Đã cập nhật mức độ dị ứng.";
        }

        await db.SaveChangesAsync(cancellationToken);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("allergies/{allergyId:long}/delete")]
    public async Task<IActionResult> RemoveAllergy(long allergyId, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var item = await db.NguoiDungDiUngs.SingleOrDefaultAsync(x => x.MaTaiKhoan == userId && x.MaDiUng == allergyId, cancellationToken);
        if (item is not null)
        {
            db.NguoiDungDiUngs.Remove(item);
            await db.SaveChangesAsync(cancellationToken);
            TempData["Success"] = "Đã xóa dị ứng khỏi hồ sơ.";
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("watch-groups")]
    public async Task<IActionResult> UpdateWatchGroups(long[]? targetIds, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var validIds = (await db.DoiTuongCanhBaos.AsNoTracking().Select(x => x.MaDoiTuong).ToListAsync(cancellationToken)).ToHashSet();
        var desired = (targetIds ?? []).Where(validIds.Contains).ToHashSet();

        var existing = await db.NguoiDungDoiTuongs.Where(x => x.MaTaiKhoan == userId).ToListAsync(cancellationToken);
        db.NguoiDungDoiTuongs.RemoveRange(existing.Where(x => !desired.Contains(x.MaDoiTuong)));

        var existingIds = existing.Select(x => x.MaDoiTuong).ToHashSet();
        foreach (var id in desired.Where(id => !existingIds.Contains(id)))
        {
            db.NguoiDungDoiTuongs.Add(new NguoiDungDoiTuong { MaTaiKhoan = userId, MaDoiTuong = id });
        }

        await db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã cập nhật nhóm đối tượng cần chú ý.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("delete")]
    public async Task<IActionResult> DeleteAccount(string confirmPassword, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var account = await db.TaiKhoans.Include(x => x.VaiTro).SingleOrDefaultAsync(x => x.MaTaiKhoan == userId, cancellationToken);
        if (account is null) return NotFound();

        if (string.IsNullOrEmpty(confirmPassword) || !BCrypt.Net.BCrypt.Verify(confirmPassword, account.MatKhau))
        {
            TempData["Error"] = "Mật khẩu xác nhận không chính xác.";
            return RedirectToAction(nameof(Index));
        }

        if (account.VaiTro?.TenVaiTro == "ADMIN")
        {
            var activeAdmins = await db.TaiKhoans.CountAsync(x => x.TrangThai == "HOAT_DONG" && x.VaiTro != null && x.VaiTro.TenVaiTro == "ADMIN", cancellationToken);
            if (activeAdmins <= 1)
            {
                TempData["Error"] = "Không thể xóa tài khoản Admin hoạt động cuối cùng.";
                return RedirectToAction(nameof(Index));
            }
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

        var hasRefs = await db.DongGopSanPhams.AnyAsync(x => x.MaTaiKhoan == userId, cancellationToken)
            || await db.KiemDuyets.AnyAsync(x => x.MaAdmin == userId, cancellationToken);
        if (hasRefs)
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

        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Success"] = "Đã xóa dữ liệu cá nhân và kết thúc phiên đăng nhập.";
        return RedirectToAction("Index", "Home");
    }

    private async Task<UserProfileViewModel?> LoadProfileModelAsync(long userId, CancellationToken cancellationToken)
    {
        var account = await db.TaiKhoans.AsNoTracking().Include(x => x.VaiTro)
            .SingleOrDefaultAsync(x => x.MaTaiKhoan == userId, cancellationToken);
        if (account is null) return null;

        var profile = await db.HoSoNguoiDungs.AsNoTracking()
            .SingleOrDefaultAsync(x => x.MaTaiKhoan == userId, cancellationToken);

        var selectedAllergies = await (
            from ua in db.NguoiDungDiUngs.AsNoTracking()
            join a in db.DiUngs.AsNoTracking() on ua.MaDiUng equals a.MaDiUng
            where ua.MaTaiKhoan == userId
            orderby a.TenDiUng
            select new UserAllergyItemViewModel
            {
                AllergyId = a.MaDiUng,
                Name = a.TenDiUng,
                Severity = ua.MucDo,
                Note = ua.GhiChu
            }).ToListAsync(cancellationToken);

        var allAllergies = await db.DiUngs.AsNoTracking().OrderBy(x => x.TenDiUng)
            .Select(x => new SelectListItem(x.TenDiUng, x.MaDiUng.ToString()))
            .ToListAsync(cancellationToken);

        var selectedTargetIds = (await db.NguoiDungDoiTuongs.AsNoTracking()
            .Where(x => x.MaTaiKhoan == userId)
            .Select(x => x.MaDoiTuong)
            .ToListAsync(cancellationToken)).ToHashSet();

        var watchGroups = await db.DoiTuongCanhBaos.AsNoTracking()
            .OrderBy(x => x.LoaiDoiTuong).ThenBy(x => x.TenDoiTuong)
            .Select(x => new WatchGroupItemViewModel
            {
                TargetId = x.MaDoiTuong,
                Code = x.MaCode,
                Name = x.TenDoiTuong,
                Type = x.LoaiDoiTuong,
                Description = x.MoTa,
                IsSelected = selectedTargetIds.Contains(x.MaDoiTuong)
            }).ToListAsync(cancellationToken);

        return new UserProfileViewModel
        {
            FullName = account.HoTen,
            Email = account.Email,
            Role = account.VaiTro?.TenVaiTro ?? "USER",
            PhoneNumber = account.SoDienThoai,
            DateOfBirth = profile?.NgaySinh,
            Gender = profile?.GioiTinh,
            SkinType = profile?.LoaiDa,
            Note = profile?.GhiChu,
            SelectedAllergies = selectedAllergies,
            AvailableAllergies = allAllergies,
            WatchGroups = watchGroups
        };
    }

    private long CurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
