using System.ComponentModel.DataAnnotations;

namespace webTraCuuSanPhamAnToan.Models.Api;

public sealed class CreateContributionForm
{
    [MaxLength(50)]
    public string? MaVach { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn loại sản phẩm (THUC_PHAM hoặc MY_PHAM).")]
    public string LoaiSanPham { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm.")]
    [MaxLength(255)]
    public string TenSanPham { get; set; } = "";

    [Range(1, long.MaxValue, ErrorMessage = "Vui lòng chọn danh mục hợp lệ.")]
    public long MaDanhMuc { get; set; }

    [MaxLength(150)]
    public string? ThuongHieu { get; set; }

    [MaxLength(150)]
    public string? NhaSanXuat { get; set; }

    [MaxLength(100)]
    public string? XuatXu { get; set; }

    public string? NguyenVanThanhPhan { get; set; }

    public List<IFormFile>? Images { get; set; }
}

public sealed class ContributionItemDto
{
    public long Id { get; init; }
    public string? Barcode { get; init; }
    public string ProductName { get; init; } = "";
    public long ProductTypeId { get; init; }
    public string ProductTypeCode { get; init; } = "";
    public long CategoryId { get; init; }
    public string CategoryName { get; init; } = "";
    public string? Brand { get; init; }
    public string? Manufacturer { get; init; }
    public string? Origin { get; init; }
    public string? RawIngredients { get; init; }
    public string Status { get; init; } = "";
    public DateTime SubmittedAt { get; init; }
    public int ImageCount { get; init; }
    public string? RejectionReason { get; init; }
    public long? ApprovedProductId { get; init; }
    public DateTime? ReviewedAt { get; init; }
}

public sealed class CreateContributionResponseDto
{
    public long ContributionId { get; init; }
    public string Status { get; init; } = "";
    public int UploadedImageCount { get; init; }
    public DateTime SubmittedAt { get; init; }
}
