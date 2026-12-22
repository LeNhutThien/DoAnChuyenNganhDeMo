using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.ViewModels;

namespace webTraCuuSanPhamAnToan.Controllers;

[Authorize(Roles = "ADMIN")]
[Route("admin/users")]
public sealed class UsersController(AppDbContext db) : WebBaseController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var users = await db.TaiKhoans.AsNoTracking().Include(x => x.VaiTro).OrderBy(x => x.HoTen).ToListAsync(cancellationToken);
        var roles = await db.VaiTros.AsNoTracking().OrderBy(x => x.TenVaiTro).ToListAsync(cancellationToken);
        return View(users.Select(user => new UserAdminViewModel
        {
            Id = user.MaTaiKhoan,
            Name = user.HoTen,
            Email = user.Email,
            Role = user.VaiTro?.TenVaiTro ?? "",
            Status = user.TrangThai,
            Roles = roles.Select(role => new SelectListItem(role.TenVaiTro, role.MaVaiTro.ToString(), user.MaVaiTro == role.MaVaiTro))
        }).ToList());
    }

    [HttpPost("{id:long}/status")]
    public async Task<IActionResult> UpdateStatus(long id, CancellationToken cancellationToken)
    {
        var account = await db.TaiKhoans.Include(x => x.VaiTro).SingleOrDefaultAsync(x => x.MaTaiKhoan == id, cancellationToken);
        if (account is null) return NotFound();
        var currentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var locking = account.TrangThai == "HOAT_DONG";
        if (locking && currentId == id.ToString())
        {
            TempData["Error"] = "Bạn không thể tự khóa tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Index));
        }
        if (locking && account.VaiTro?.TenVaiTro == "ADMIN" && await ActiveAdminCount(cancellationToken) <= 1)
        {
            TempData["Error"] = "Không thể khóa Admin hoạt động cuối cùng.";
            return RedirectToAction(nameof(Index));
        }

        account.TrangThai = locking ? "BI_KHOA" : "HOAT_DONG";
        await db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = locking ? "Đã khóa tài khoản." : "Đã mở khóa tài khoản.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:long}/role")]
    public async Task<IActionResult> UpdateRole(long id, long roleId, CancellationToken cancellationToken)
    {
        var account = await db.TaiKhoans.Include(x => x.VaiTro).SingleOrDefaultAsync(x => x.MaTaiKhoan == id, cancellationToken);
        var newRole = await db.VaiTros.FindAsync([roleId], cancellationToken);
        if (account is null || newRole is null) return NotFound();
        var currentId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (currentId == id.ToString() && newRole.TenVaiTro != "ADMIN")
        {
            TempData["Error"] = "Bạn không thể tự hạ quyền tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Index));
        }
        if (account.TrangThai == "HOAT_DONG" && account.VaiTro?.TenVaiTro == "ADMIN" && newRole.TenVaiTro != "ADMIN" && await ActiveAdminCount(cancellationToken) <= 1)
        {
            TempData["Error"] = "Không thể hạ quyền Admin hoạt động cuối cùng.";
            return RedirectToAction(nameof(Index));
        }

        account.MaVaiTro = newRole.MaVaiTro;
        await db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã cập nhật vai trò.";
        return RedirectToAction(nameof(Index));
    }

    private Task<int> ActiveAdminCount(CancellationToken cancellationToken) =>
        db.TaiKhoans.CountAsync(x => x.TrangThai == "HOAT_DONG" && x.VaiTro != null && x.VaiTro.TenVaiTro == "ADMIN", cancellationToken);
}
