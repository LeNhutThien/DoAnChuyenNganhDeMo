using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace webTraCuuSanPhamAnToan.Models.ViewModels;

public sealed class IngredientViewModel
{
    public long? Id { get; set; }

    [Required, StringLength(200)]
    public string Name { get; set; } = "";

    [StringLength(200)]
    public string? ScientificName { get; set; }

    public string? Description { get; set; }
    public string? Benefits { get; set; }
    public string? Group { get; set; }
    public string? ApplicableProductTypes { get; set; }
    public string Aliases { get; set; } = "";
    public List<long> SelectedAllergies { get; set; } = [];
    public IEnumerable<SelectListItem> AllergyOptions { get; set; } = [];
}

public sealed class WarningRuleViewModel
{
    public long? Id { get; set; }
    [Required] public long IngredientId { get; set; }
    public long? ProductTypeId { get; set; }
    [Required] public string WarningLevel { get; set; } = "YELLOW";
    public string? Condition { get; set; }
    public string? Source { get; set; }
    public List<long> SelectedTargets { get; set; } = [];
}

public sealed class AnalysisTestViewModel
{
    public long ProductTypeId { get; set; }
    public string IngredientText { get; set; } = "";
    public IEnumerable<SelectListItem> ProductTypes { get; set; } = [];
    public Services.AnalysisResult? Result { get; set; }
}
