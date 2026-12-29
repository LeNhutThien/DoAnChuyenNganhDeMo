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

[Route("api/auth")]
public sealed class AuthApiController(AppDbContext db, JwtTokenService jwtTokenService) : ApiControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.TaiKhoans.AsNoTracking().AnyAsync(x => x.Email.ToLower() == email, cancellationToken))
            return ConflictError("Email này đã được đăng ký.", "EMAIL_ALREADY_EXISTS");

        var userRole = await db.VaiTros.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TenVaiTro == "USER", cancellationToken);
        if (userRole is null)
            return StatusCode(StatusCodes.Status500InternalServerError,
                ApiResponse<object>.Fail("Hệ thống chưa được khởi tạo vai trò USER.", "ROLE_NOT_INITIALIZED"));

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var account = new TaiKhoan
        {
            MaVaiTro = userRole.MaVaiTro,
            HoTen = request.FullName.Trim(),
            Email = email,
            SoDienThoai = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
            MatKhau = BCrypt.Net.BCrypt.HashPassword(request.Password),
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
        await transaction.CommitAsync(cancellationToken);

        var (token, expiresAt, _) = jwtTokenService.GenerateToken(account, "USER");
        return CreatedResponse(new AuthResponse
        {
            AccessToken = token,
            ExpiresAt = expiresAt,
            User = MapUser(account, "USER")
        }, "Đăng ký tài khoản thành công.");
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var account = await db.TaiKhoans.AsNoTracking()
            .Include(x => x.VaiTro)
            .SingleOrDefaultAsync(x => x.Email.ToLower() == email, cancellationToken);

        if (account is null || !BCrypt.Net.BCrypt.Verify(request.Password, account.MatKhau))
            return UnauthorizedError("Email hoặc mật khẩu không chính xác.", "INVALID_CREDENTIALS");

        if (account.TrangThai != "HOAT_DONG")
            return ForbiddenError("Tài khoản của bạn đã bị khóa. Vui lòng liên hệ quản trị viên.", "ACCOUNT_LOCKED");

        var roleName = account.VaiTro?.TenVaiTro ?? "USER";
        var (token, expiresAt, _) = jwtTokenService.GenerateToken(account, roleName);

        return OkResponse(new AuthResponse
        {
            AccessToken = token,
            ExpiresAt = expiresAt,
            User = MapUser(account, roleName)
        }, "Đăng nhập thành công.");
    }

    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        var jti = User.FindFirstValue(JwtRegisteredClaimNames.Jti);
        var expRaw = User.FindFirstValue(JwtRegisteredClaimNames.Exp);
        DateTime? expiresAt = long.TryParse(expRaw, out var expSeconds)
            ? DateTimeOffset.FromUnixTimeSeconds(expSeconds).UtcDateTime
            : null;

        if (!string.IsNullOrWhiteSpace(jti))
            jwtTokenService.RevokeToken(jti, expiresAt);

        return OkResponse(new { loggedOut = true }, "Đăng xuất thành công.");
    }

    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var account = await db.TaiKhoans.SingleOrDefaultAsync(x => x.MaTaiKhoan == userId, cancellationToken);
        if (account is null)
            return NotFoundError("Không tìm thấy tài khoản.", "USER_NOT_FOUND");

        if (!BCrypt.Net.BCrypt.Verify(request.CurrentPassword, account.MatKhau))
            return BadRequestError("Mật khẩu hiện tại không chính xác.", "INVALID_CURRENT_PASSWORD");

        account.MatKhau = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        await db.SaveChangesAsync(cancellationToken);

        return OkResponse(new { changed = true }, "Đổi mật khẩu thành công.");
    }

    private static UserAccountDto MapUser(TaiKhoan account, string roleName) => new()
    {
        UserId = account.MaTaiKhoan,
        FullName = account.HoTen,
        Email = account.Email,
        PhoneNumber = account.SoDienThoai,
        Role = roleName,
        Status = account.TrangThai,
        CreatedAt = account.NgayTao
    };
}
