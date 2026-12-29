using System.ComponentModel.DataAnnotations;

namespace webTraCuuSanPhamAnToan.Models.Api;

public sealed class ScanHistorySummaryDto
{
    public long HistoryId { get; init; }
    public long? ProductId { get; init; }
    public string? ProductName { get; init; }
    public string ScanType { get; init; } = "";
    public string? ScanValue { get; init; }
    public DateTime ScannedAt { get; init; }
    public string WarningLevel { get; init; } = "UNKNOWN";
    public string DataCompleteness { get; init; } = "PARTIAL";
    public int TotalIngredients { get; init; }
    public int UnknownIngredients { get; init; }
}

public sealed class WarningDetailDto
{
    public long Id { get; init; }
    public long? IngredientId { get; init; }
    public string DetectedName { get; init; } = "";
    public string WarningLevel { get; init; } = "";
    public string? Reason { get; init; }
    public string? Source { get; init; }
    public string WarningGroup { get; init; } = "";
}

public sealed class ScanHistoryDetailDto
{
    public long HistoryId { get; init; }
    public long? ProductId { get; init; }
    public ProductSummaryDto? Product { get; init; }
    public string ScanType { get; init; } = "";
    public string? ScanValue { get; init; }
    public DateTime ScannedAt { get; init; }
    public string WarningLevel { get; init; } = "UNKNOWN";
    public string DataCompleteness { get; init; } = "PARTIAL";
    public int TotalIngredients { get; init; }
    public int UnknownIngredients { get; init; }
    public string? Conclusion { get; init; }
    public DateTime? AnalyzedAt { get; init; }
    public IReadOnlyList<WarningDetailDto> Warnings { get; init; } = [];
}

public sealed class FavoriteItemDto
{
    public long FavoriteId { get; init; }
    public DateTime AddedAt { get; init; }
    public ProductSummaryDto Product { get; init; } = null!;
}

public sealed class AddFavoriteRequest
{
    [Range(1, long.MaxValue, ErrorMessage = "ProductId không hợp lệ.")]
    public long ProductId { get; set; }
}
