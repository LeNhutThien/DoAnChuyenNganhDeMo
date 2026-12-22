using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace webTraCuuSanPhamAnToan.Models.ViewModels;

public sealed class ProductFormViewModel
{
    public long? MaSanPham { get; set; }

    [Required, StringLength(255)]
    public string TenSanPham { get; set; } = "";

    [Required]
    public long MaLoai { get; set; }

    [Required]
    public long MaDanhMuc { get; set; }

    [StringLength(50)]
    public string? MaVach { get; set; }

    [StringLength(150)]
    public string? ThuongHieu { get; set; }

    [StringLength(150)]
    public string? NhaSanXuat { get; set; }

    [StringLength(100)]
    public string? XuatXu { get; set; }

    public string? MoTa { get; set; }
    public string? NguyenVanThanhPhan { get; set; }
    public List<long> SelectedIngredients { get; set; } = [];
    public IEnumerable<SelectListItem> ProductTypes { get; set; } = [];
    public IEnumerable<SelectListItem> Categories { get; set; } = [];
    public IEnumerable<SelectListItem> Ingredients { get; set; } = [];
}

public sealed class DashboardViewModel
{
    public int ProductCount { get; set; }
    public int IngredientCount { get; set; }
    public int PendingContributionCount { get; set; }
    public int ScanCount { get; set; }
    public IReadOnlyList<TopWarningViewModel> TopWarnings { get; set; } = [];
}

public sealed class TopWarningViewModel
{
    public string IngredientName { get; set; } = "";
    public int Count { get; set; }
}
