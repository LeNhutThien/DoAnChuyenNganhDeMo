using System.ComponentModel.DataAnnotations;

namespace webTraCuuSanPhamAnToan.Models.Api;

public sealed class HealthProfileDto
{
    public long UserId { get; init; }
    public string FullName { get; init; } = "";
    public string Email { get; init; } = "";
    public string? PhoneNumber { get; init; }
    public DateOnly? NgaySinh { get; init; }
    public string? GioiTinh { get; init; }
    public string? LoaiDa { get; init; }
    public string? GhiChu { get; init; }
}

public sealed class UpdateHealthProfileRequest
{
    [MaxLength(100)]
    public string? FullName { get; set; }

    [MaxLength(20)]
    public string? PhoneNumber { get; set; }

    public DateOnly? NgaySinh { get; set; }

    [MaxLength(30)]
    public string? GioiTinh { get; set; }

    [MaxLength(50)]
    public string? LoaiDa { get; set; }

    [MaxLength(500)]
    public string? GhiChu { get; set; }
}

public sealed class WatchGroupDto
{
    public long TargetId { get; init; }
    public string Code { get; init; } = "";
    public string Name { get; init; } = "";
    public string Type { get; init; } = "";
    public string? Description { get; init; }
    public bool IsSelected { get; init; }
}

public sealed class UpdateWatchGroupsRequest
{
    public string[]? Codes { get; set; }
}

public sealed class UserAllergyDto
{
    public long Id { get; init; }
    public long AllergyId { get; init; }
    public string AllergyName { get; init; } = "";
    public string? Severity { get; init; }
    public string? Note { get; init; }
}

public sealed class AddAllergyRequest
{
    [Range(1, long.MaxValue, ErrorMessage = "AllergyId không hợp lệ.")]
    public long AllergyId { get; set; }

    [MaxLength(30)]
    public string? Severity { get; set; }

    [MaxLength(300)]
    public string? Note { get; set; }
}

public sealed class AllergyCatalogDto
{
    public long AllergyId { get; init; }
    public string Name { get; init; } = "";
    public string? Description { get; init; }
}

public sealed class DeleteAccountRequest
{
    [Required(ErrorMessage = "Vui lòng nhập mật khẩu để xác nhận xóa tài khoản.")]
    public string ConfirmPassword { get; set; } = "";
}
