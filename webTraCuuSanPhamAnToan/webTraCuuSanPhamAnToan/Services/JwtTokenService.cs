using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.IdentityModel.Tokens;
using webTraCuuSanPhamAnToan.Models.Entities;

namespace webTraCuuSanPhamAnToan.Services;

public sealed class JwtTokenService(IConfiguration configuration, IMemoryCache cache)
{
    private const string RevokedPrefix = "jwt_revoked:";

    public (string Token, DateTime ExpiresAtUtc, string Jti) GenerateToken(TaiKhoan account, string roleName)
    {
        var key = configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key is not configured.");
        var issuer = configuration["Jwt:Issuer"] ?? "IngredientCheckerApi";
        var audience = configuration["Jwt:Audience"] ?? "IngredientCheckerMobile";
        var expiryMinutes = configuration.GetValue("Jwt:ExpiryMinutes", 1440);

        var jti = Guid.NewGuid().ToString("N");
        var expiresAtUtc = DateTime.UtcNow.AddMinutes(expiryMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, account.MaTaiKhoan.ToString()),
            new(JwtRegisteredClaimNames.Email, account.Email),
            new(JwtRegisteredClaimNames.Jti, jti),
            new(ClaimTypes.NameIdentifier, account.MaTaiKhoan.ToString()),
            new(ClaimTypes.Name, account.HoTen),
            new(ClaimTypes.Email, account.Email),
            new(ClaimTypes.Role, roleName)
        };

        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc, jti);
    }

    public void RevokeToken(string jti, DateTime? expiresAtUtc)
    {
        if (string.IsNullOrWhiteSpace(jti)) return;
        var ttl = expiresAtUtc.HasValue && expiresAtUtc.Value > DateTime.UtcNow
            ? expiresAtUtc.Value - DateTime.UtcNow
            : TimeSpan.FromDays(1);
        cache.Set($"{RevokedPrefix}{jti}", true, ttl);
    }

    public bool IsRevoked(string? jti) =>
        !string.IsNullOrWhiteSpace(jti) && cache.TryGetValue($"{RevokedPrefix}{jti}", out _);
}
