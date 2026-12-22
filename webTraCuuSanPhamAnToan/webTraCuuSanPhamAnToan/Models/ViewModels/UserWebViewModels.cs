using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using webTraCuuSanPhamAnToan.Models.Entities;
using webTraCuuSanPhamAnToan.Services;

namespace webTraCuuSanPhamAnToan.Models.ViewModels;

public sealed class RegisterViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên."), StringLength(100)]
    public string FullName { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ."), StringLength(150)]
    public string Email { get; set; } = "";

    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập mật khẩu."), MinLength(6, ErrorMessage = "Mật khẩu tối thiểu 6 ký tự."), DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng xác nhận mật khẩu."), Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp."), DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";
}

public sealed class UserHomeViewModel
{
    public int ProductCount { get; set; }
    public int IngredientCount { get; set; }
    public int RuleCount { get; set; }
    public IReadOnlyList<SanPham> FeaturedProducts { get; set; } = [];
    public IReadOnlyList<LoaiSanPham> ProductTypes { get; set; } = [];
}

public sealed class UserProductListViewModel
{
    public string? Search { get; set; }
    public long? ProductTypeId { get; set; }
    public long? CategoryId { get; set; }
    public IReadOnlyList<SanPham> Products { get; set; } = [];
    public IEnumerable<SelectListItem> ProductTypes { get; set; } = [];
    public IEnumerable<SelectListItem> Categories { get; set; } = [];
    public HashSet<long> FavoriteIds { get; set; } = [];
}

public sealed class UserProductDetailViewModel
{
    public SanPham Product { get; set; } = null!;
    public IReadOnlyList<SanPhamThanhPhan> StructuredIngredients { get; set; } = [];
    public DetailedAnalysisResult? Analysis { get; set; }
    public IReadOnlyList<IngredientInteractionWarning> Interactions { get; set; } = [];
    public IReadOnlyList<SaferAlternativeProduct> SaferAlternatives { get; set; } = [];
    public bool IsFavorite { get; set; }
    public bool IsPersonalized { get; set; }
}

public sealed class UserAnalysisPageViewModel
{
    public string Mode { get; set; } = "barcode";
    public string? Barcode { get; set; }
    public long? ProductTypeId { get; set; }
    public string? OcrText { get; set; }
    public SanPham? FoundProduct { get; set; }
    public ExternalBarcodeProduct? ExternalProduct { get; set; }
    public IReadOnlyList<string> ExternalSourcesTried { get; set; } = [];
    public IReadOnlyList<string> ExternalNotices { get; set; } = [];
    public DetailedAnalysisResult? Result { get; set; }
    public IReadOnlyList<IngredientInteractionWarning> Interactions { get; set; } = [];
    public IReadOnlyList<SaferAlternativeProduct> SaferAlternatives { get; set; } = [];
    public long? SavedHistoryId { get; set; }
    public bool IsFavorite { get; set; }
    public bool IsPersonalized { get; set; }
    public string? LookupMessage { get; set; }
    public bool NeedsProductTypeSelection { get; set; }
    public IEnumerable<SelectListItem> ProductTypes { get; set; } = [];

    // Dedicated cosmetic interaction checker tab
    public string? RoutineText { get; set; }
    public HashSet<string> SelectedActiveCodes { get; set; } = [];
    public IReadOnlyList<CosmeticActiveOption> CosmeticActiveOptions { get; set; } = [];
    public bool InteractionChecked { get; set; }
}

public sealed class UserProfileViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên."), StringLength(100)]
    public string FullName { get; set; } = "";

    public string Email { get; set; } = "";
    public string Role { get; set; } = "";

    [StringLength(20)]
    public string? PhoneNumber { get; set; }

    public DateOnly? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public string? SkinType { get; set; }
    public string? Note { get; set; }

    public IReadOnlyList<UserAllergyItemViewModel> SelectedAllergies { get; set; } = [];
    public IEnumerable<SelectListItem> AvailableAllergies { get; set; } = [];
    public IReadOnlyList<WatchGroupItemViewModel> WatchGroups { get; set; } = [];
}

public sealed class UserAllergyItemViewModel
{
    public long AllergyId { get; set; }
    public string Name { get; set; } = "";
    public string? Severity { get; set; }
    public string? Note { get; set; }
}

public sealed class WatchGroupItemViewModel
{
    public long TargetId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public string? Description { get; set; }
    public bool IsSelected { get; set; }
}

public sealed class ScanHistoryItemViewModel
{
    public long HistoryId { get; set; }
    public long? ProductId { get; set; }
    public string? ProductName { get; set; }
    public string ScanType { get; set; } = "";
    public string? ScanValue { get; set; }
    public DateTime ScannedAt { get; set; }
    public string WarningLevel { get; set; } = "UNKNOWN";
    public string DataCompleteness { get; set; } = "PARTIAL";
    public int TotalIngredients { get; set; }
    public int UnknownIngredients { get; set; }
}

public sealed class ScanHistoryDetailViewModel
{
    public LichSuQuet History { get; set; } = null!;
    public SanPham? Product { get; set; }
    public KetQuaPhanTich? Result { get; set; }
    public IReadOnlyList<ChiTietCanhBao> Warnings { get; set; } = [];
}

public sealed class UserContributionItemViewModel
{
    public long Id { get; set; }
    public string ProductName { get; set; } = "";
    public string? Barcode { get; set; }
    public string ProductTypeName { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public string Status { get; set; } = "";
    public DateTime SubmittedAt { get; set; }
    public int ImageCount { get; set; }
    public string? RejectionReason { get; set; }
    public long? ApprovedProductId { get; set; }
}

public sealed class UserContributionFormViewModel
{
    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm."), StringLength(255)]
    public string ProductName { get; set; } = "";

    [StringLength(50)]
    public string? Barcode { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn loại sản phẩm.")]
    public long ProductTypeId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
    public long CategoryId { get; set; }

    [StringLength(150)]
    public string? Brand { get; set; }

    [StringLength(150)]
    public string? Manufacturer { get; set; }

    [StringLength(100)]
    public string? Origin { get; set; }

    public string? OcrText { get; set; }
    public List<IFormFile>? Images { get; set; }

    public IEnumerable<SelectListItem> ProductTypes { get; set; } = [];
    public IReadOnlyList<CategoryOptionViewModel> Categories { get; set; } = [];
}

public sealed class CategoryOptionViewModel
{
    public long Id { get; set; }
    public long ProductTypeId { get; set; }
    public string Name { get; set; } = "";
}
