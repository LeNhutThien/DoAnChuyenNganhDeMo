using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace webTraCuuSanPhamAnToan.Models.ViewModels;

public sealed class UserAdminViewModel
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
    public string Status { get; set; } = "";
    public IEnumerable<SelectListItem> Roles { get; set; } = [];
}

public sealed class ContributionReviewViewModel
{
    public long Id { get; set; }
    public string SubmittedBy { get; set; } = "";
    public string? Barcode { get; set; }

    [Required, StringLength(255)]
    public string ProductName { get; set; } = "";

    [Required]
    public long ProductTypeId { get; set; }

    [Required]
    public long CategoryId { get; set; }

    public string? Brand { get; set; }
    public string? Manufacturer { get; set; }
    public string? Origin { get; set; }
    public string? OcrText { get; set; }
    public string? RejectionReason { get; set; }
    public IEnumerable<SelectListItem> ProductTypes { get; set; } = [];
    public IEnumerable<SelectListItem> Categories { get; set; } = [];
    public IReadOnlyList<ContributionImageViewModel> Images { get; set; } = [];
}

public sealed class ContributionImageViewModel
{
    public long Id { get; set; }
    public string Kind { get; set; } = "";
}

public sealed class CatalogIndexViewModel
{
    public IReadOnlyList<Entities.DanhMuc> Categories { get; set; } = [];
    public IReadOnlyList<Entities.DiUng> Allergies { get; set; } = [];
    public IReadOnlyList<Entities.DoiTuongCanhBao> WarningTargets { get; set; } = [];
    public IReadOnlyDictionary<long, string> ProductTypes { get; set; } = new Dictionary<long, string>();
}

public sealed class CategoryFormViewModel
{
    public long? Id { get; set; }
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required] public long ProductTypeId { get; set; }
    public string? Description { get; set; }
    public IEnumerable<SelectListItem> ProductTypes { get; set; } = [];
}

public sealed class AllergyFormViewModel
{
    public long? Id { get; set; }
    [Required, StringLength(150)] public string Name { get; set; } = "";
    public string? Description { get; set; }
}

public sealed class WarningTargetFormViewModel
{
    public long? Id { get; set; }
    [Required, StringLength(50)] public string Code { get; set; } = "";
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Required, StringLength(30)] public string Type { get; set; } = "OTHER";
    public string? Description { get; set; }
}
