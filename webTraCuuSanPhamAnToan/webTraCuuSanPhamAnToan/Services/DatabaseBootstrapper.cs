using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Entities;

namespace webTraCuuSanPhamAnToan.Services;

public static class DatabaseBootstrapper
{
    public static async Task SeedConfiguredAccountsAsync(IServiceProvider services, IConfiguration configuration)
    {
        var users = new[]
        {
            (Role: "ADMIN", Name: configuration["BootstrapUsers:AdminName"] ?? "Administrator",
                Email: configuration["BootstrapUsers:AdminEmail"], Password: configuration["BootstrapUsers:AdminPassword"]),
            (Role: "EXPERT", Name: configuration["BootstrapUsers:ExpertName"] ?? "Ingredient Expert",
                Email: configuration["BootstrapUsers:ExpertEmail"], Password: configuration["BootstrapUsers:ExpertPassword"])
        };
        if (!users.Any(x => !string.IsNullOrWhiteSpace(x.Email) && !string.IsNullOrWhiteSpace(x.Password))) return;

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (!await db.Database.CanConnectAsync())
            throw new InvalidOperationException("Không thể kết nối SQL Server để khởi tạo tài khoản. Hãy chạy ingredient_checker.sql và kiểm tra ConnectionStrings:DefaultConnection.");

        foreach (var user in users.Where(x => !string.IsNullOrWhiteSpace(x.Email) && !string.IsNullOrWhiteSpace(x.Password)))
        {
            var role = await db.VaiTros.SingleOrDefaultAsync(x => x.TenVaiTro == user.Role);
            if (role is null)
                throw new InvalidOperationException($"Không tìm thấy vai trò {user.Role}. Hãy chạy ingredient_checker.sql trước.");
            var email = user.Email!.Trim().ToLowerInvariant();
            if (await db.TaiKhoans.AnyAsync(x => x.Email == email)) continue;
            db.TaiKhoans.Add(new TaiKhoan
            {
                MaVaiTro = role.MaVaiTro,
                HoTen = user.Name,
                Email = email,
                MatKhau = BCrypt.Net.BCrypt.HashPassword(user.Password),
                TrangThai = "HOAT_DONG",
                NgayTao = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();
    }
}
