using System.ComponentModel.DataAnnotations;

namespace webTraCuuSanPhamAnToan.Models.Api;

public sealed class AnalyzeBarcodeRequest
{
    [Required(ErrorMessage = "Vui lòng nhập mã vạch.")]
    [MaxLength(50)]
    public string Barcode { get; set; } = "";

    public string? ProductType { get; set; }
    public long? ProductTypeId { get; set; }
}

public sealed class AnalyzeOcrRequest
{
    [Required(ErrorMessage = "Vui lòng nhập nội dung bảng thành phần.")]
    public string OcrText { get; set; } = "";

    public string? ProductType { get; set; }
    public long? ProductTypeId { get; set; }
}

public sealed class CheckInteractionsRequest
{
    public string[]? ActiveCodes { get; set; }
    public string? RoutineText { get; set; }
}

public sealed class AnalyzedIngredientDto
{
    public string Input { get; init; } = "";
    public long? IngredientId { get; init; }
    public string? CanonicalName { get; init; }
    public string MatchType { get; init; } = "UNKNOWN";
    public string WarningLevel { get; init; } = "UNKNOWN";
    public string GeneralWarningLevel { get; init; } = "UNKNOWN";
    public IReadOnlyList<string> GeneralReasons { get; init; } = [];
    public IReadOnlyList<string> PersonalReasons { get; init; } = [];
    public IReadOnlyList<string> Sources { get; init; } = [];
}

public sealed class InteractionWarningDto
{
    public string GroupA { get; init; } = "";
    public string MatchedA { get; init; } = "";
    public string GroupB { get; init; } = "";
    public string MatchedB { get; init; } = "";
    public string Severity { get; init; } = "";
    public string Reason { get; init; } = "";
    public string Advice { get; init; } = "";
}

public sealed class DataSourceInfoDto
{
    public string SourceCode { get; init; } = "";
    public string SourceName { get; init; } = "";
    public string? SourceUrl { get; init; }
    public string VerificationStatus { get; init; } = "CHUA_XAC_MINH";
    public bool IsExternal { get; init; }
    public bool IdentityOnly { get; init; }
    public IReadOnlyList<string> SourcesTried { get; init; } = [];
    public IReadOnlyList<string> Notices { get; init; } = [];
}

public sealed class ExternalProductSummaryDto
{
    public string Barcode { get; init; } = "";
    public string ProductName { get; init; } = "";
    public string? Brand { get; init; }
    public string? Origin { get; init; }
    public string? IngredientText { get; init; }
    public string? ImageUrl { get; init; }
    public string? Categories { get; init; }
    public string? DetectedProductType { get; init; }
}

public sealed class WarningGroupsDto
{
    public IReadOnlyList<string> Chung { get; init; } = [];
    public IReadOnlyList<string> CaNhan { get; init; } = [];
    public IReadOnlyList<string> Cheo { get; init; } = [];
}

public sealed class AnalysisResponseDto
{
    public long? ProductId { get; init; }
    public ProductSummaryDto? Product { get; init; }
    public ExternalProductSummaryDto? ExternalProduct { get; init; }
    public long ProductTypeId { get; init; }
    public string ProductTypeCode { get; init; } = "";
    public string WarningLevel { get; init; } = "UNKNOWN";
    public string DataCompleteness { get; init; } = "PARTIAL";
    public string Recommendation { get; init; } = "";
    public bool IsPersonalized { get; init; }
    public bool NeedsProductTypeSelection { get; init; }
    public long? SavedHistoryId { get; init; }
    public DataSourceInfoDto DataSource { get; init; } = null!;
    public WarningGroupsDto WarningGroups { get; init; } = new();
    public IReadOnlyList<AnalyzedIngredientDto> Ingredients { get; init; } = [];
    public IReadOnlyList<InteractionWarningDto> Interactions { get; init; } = [];
    public IReadOnlyList<SaferAlternativeDto> SaferAlternatives { get; init; } = [];
}
