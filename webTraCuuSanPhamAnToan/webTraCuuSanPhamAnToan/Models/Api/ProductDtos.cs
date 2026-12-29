namespace webTraCuuSanPhamAnToan.Models.Api;

public sealed class ProductTypeDto
{
    public long Id { get; init; }
    public string Code { get; init; } = "";
    public string Name { get; init; } = "";
    public string? Description { get; init; }
}

public sealed class CategoryDto
{
    public long Id { get; init; }
    public long ProductTypeId { get; init; }
    public string ProductTypeCode { get; init; } = "";
    public string Name { get; init; } = "";
    public string? Description { get; init; }
}

public sealed class ProductSummaryDto
{
    public long Id { get; init; }
    public string? Barcode { get; init; }
    public string Name { get; init; } = "";
    public long ProductTypeId { get; init; }
    public string ProductTypeCode { get; init; } = "";
    public long CategoryId { get; init; }
    public string CategoryName { get; init; } = "";
    public string? Brand { get; init; }
    public string? Origin { get; init; }
    public string? ImageUrl { get; init; }
    public string? DataSource { get; init; }
    public string VerificationStatus { get; init; } = "";
}

public sealed class ProductIngredientDto
{
    public long IngredientId { get; init; }
    public string Name { get; init; } = "";
    public string? ScientificName { get; init; }
    public int Position { get; init; }
    public string? Concentration { get; init; }
    public string? Note { get; init; }
}

public sealed class ProductDetailDto
{
    public long Id { get; init; }
    public string? Barcode { get; init; }
    public string Name { get; init; } = "";
    public long ProductTypeId { get; init; }
    public string ProductTypeCode { get; init; } = "";
    public long CategoryId { get; init; }
    public string CategoryName { get; init; } = "";
    public string? Brand { get; init; }
    public string? Manufacturer { get; init; }
    public string? Origin { get; init; }
    public string? ImageUrl { get; init; }
    public string? Description { get; init; }
    public string? RawIngredients { get; init; }
    public string? DataSource { get; init; }
    public string VerificationStatus { get; init; } = "";
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
    public IReadOnlyList<ProductIngredientDto> Ingredients { get; init; } = [];
    public AnalysisResponseDto? Analysis { get; init; }
    public bool IsFavorite { get; init; }
}

public sealed class SaferAlternativeDto
{
    public ProductSummaryDto Product { get; init; } = null!;
    public string WarningLevel { get; init; } = "";
    public string DataCompleteness { get; init; } = "";
    public bool SameCategory { get; init; }
    public string Summary { get; init; } = "";
}
