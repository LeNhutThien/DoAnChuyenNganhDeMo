using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Entities;
using webTraCuuSanPhamAnToan.Models.ViewModels;

namespace webTraCuuSanPhamAnToan.Controllers;

public sealed class AuthController(AppDbContext db) : WebBaseController
{
    [AllowAnonymous]
    [HttpGet("/login")]
    public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

    [AllowAnonymous]
    [HttpPost("/login")]
    public async Task<IActionResult> Login(LoginViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);

        var email = model.Email.Trim().ToLowerInvariant();
        var account = await db.TaiKhoans.AsNoTracking()
            .Include(x => x.VaiTro)
            .SingleOrDefaultAsync(x => x.Email.ToLower() == email, cancellationToken);
        if (account is null || !BCrypt.Net.BCrypt.Verify(model.Password, account.MatKhau))
        {
            ModelState.AddModelError("", "Email hoặc mật khẩu không chính xác.");
            return View(model);
        }
        if (account.TrangThai != "HOAT_DONG")
        {
            ModelState.AddModelError("", "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên.");
            return View(model);
        }

        var roleName = account.VaiTro?.TenVaiTro ?? "USER";
        await SignInAccountAsync(account, roleName, model.RememberMe);

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);
        return roleName switch
        {
            "ADMIN" => RedirectToAction("Index", "Dashboard"),
            "EXPERT" => RedirectToAction("Index", "Products"),
            _ => RedirectToAction("Index", "Home")
        };
    }

    [AllowAnonymous]
    [HttpGet("/register")]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");
        return View(new RegisterViewModel());
    }

    [AllowAnonymous]
    [HttpPost("/register")]
    public async Task<IActionResult> Register(RegisterViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View(model);

        var email = model.Email.Trim().ToLowerInvariant();
        if (await db.TaiKhoans.AnyAsync(x => x.Email.ToLower() == email, cancellationToken))
        {
            ModelState.AddModelError(nameof(model.Email), "Email này đã được đăng ký.");
            return View(model);
        }

        var userRole = await db.VaiTros.SingleOrDefaultAsync(x => x.TenVaiTro == "USER", cancellationToken);
        if (userRole is null)
        {
            ModelState.AddModelError("", "Hệ thống chưa được khởi tạo vai trò USER.");
            return View(model);
        }

        var account = new TaiKhoan
        {
            MaVaiTro = userRole.MaVaiTro,
            HoTen = model.FullName.Trim(),
            Email = email,
            SoDienThoai = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim(),
            MatKhau = BCrypt.Net.BCrypt.HashPassword(model.Password),
            TrangThai = "HOAT_DONG",
            NgayTao = DateTime.UtcNow
        };
        db.TaiKhoans.Add(account);
        await db.SaveChangesAsync(cancellationToken);

        db.HoSoNguoiDungs.Add(new HoSoNguoiDung
        {
            MaTaiKhoan = account.MaTaiKhoan
        });
        await db.SaveChangesAsync(cancellationToken);

        await SignInAccountAsync(account, "USER", isPersistent: false);
        TempData["Success"] = "Đăng ký thành công! Bạn có thể thiết lập hồ sơ dị ứng và đối tượng cần chú ý ngay bên dưới.";
        return RedirectToAction("Index", "Profile");
    }

    [Authorize]
    [HttpPost("/logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    [HttpGet("/access-denied")]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("AccessDenied");
    }

    private Task SignInAccountAsync(TaiKhoan account, string roleName, bool isPersistent)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.MaTaiKhoan.ToString()),
            new(ClaimTypes.Name, account.HoTen),
            new(ClaimTypes.Email, account.Email),
            new(ClaimTypes.Role, roleName)
        };
        return HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
            new AuthenticationProperties { IsPersistent = isPersistent, AllowRefresh = true });
    }
}
