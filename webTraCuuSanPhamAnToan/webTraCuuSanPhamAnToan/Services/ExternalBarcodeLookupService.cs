using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;

namespace webTraCuuSanPhamAnToan.Services;

public sealed record ExternalBarcodeProduct(
    string Barcode,
    string ProductName,
    string? Brand,
    string? Origin,
    string? IngredientText,
    string? ImageUrl,
    string? Categories,
    string SourceCode,
    string SourceName,
    string SourceUrl,
    string? DetectedProductType,
    bool IdentityOnly);

public sealed record ExternalBarcodeLookupResult(
    bool Found,
    ExternalBarcodeProduct? Product,
    IReadOnlyList<string> SourcesTried,
    IReadOnlyList<string> Notices);

public sealed partial class ExternalBarcodeLookupService(
    HttpClient httpClient,
    IMemoryCache cache,
    IConfiguration configuration,
    ILogger<ExternalBarcodeLookupService> logger)
{
    private static readonly ConcurrentDictionary<string, Queue<DateTimeOffset>> RateWindows = new();
    private static readonly object RateLock = new();

    private int OffFamilyLimitPerMinute => configuration.GetValue("ExternalApis:OffFamilyLimitPerMinute", 12);
    private int UpcItemDbLimitPerMinute => configuration.GetValue("ExternalApis:UpcItemDbLimitPerMinute", 5);
    private string OpenFoodFactsBaseUrl => (configuration["ExternalApis:OpenFoodFactsBaseUrl"] ?? "https://world.openfoodfacts.org").TrimEnd('/');
    private string OpenBeautyFactsBaseUrl => (configuration["ExternalApis:OpenBeautyFactsBaseUrl"] ?? "https://world.openbeautyfacts.org").TrimEnd('/');
    private string OpenProductsFactsBaseUrl => (configuration["ExternalApis:OpenProductsFactsBaseUrl"] ?? "https://world.openproductsfacts.org").TrimEnd('/');
    private string UpcItemDbLookupUrl => configuration["ExternalApis:UpcItemDbLookupUrl"] ?? "https://api.upcitemdb.com/prod/trial/lookup";

    public async Task<ExternalBarcodeLookupResult> LookupAsync(
        string barcode,
        string? preferredTypeCode,
        CancellationToken cancellationToken = default)
    {
        var cleaned = barcode.Trim();
        if (!ValidBarcode().IsMatch(cleaned))
        {
            return new ExternalBarcodeLookupResult(
                false, null, [], ["Mã vạch không hợp lệ (chỉ chấp nhận 4–32 ký tự chữ/số/gạch ngang)."]);
        }

        var cacheKey = $"ext_barcode:{(preferredTypeCode ?? "AUTO")}:{cleaned}";
        if (cache.TryGetValue(cacheKey, out ExternalBarcodeLookupResult? cached) && cached is not null)
            return cached;

        var tried = new List<string>();
        var notices = new List<string>();
        ExternalBarcodeProduct? found = null;

        if (string.Equals(preferredTypeCode, "THUC_PHAM", StringComparison.OrdinalIgnoreCase))
        {
            found = await TryOpenFoodFactsV2Async(cleaned, tried, notices, cancellationToken);
            if (found is null)
                found = await TryUpcItemDbAsync(cleaned, tried, notices, cancellationToken);
        }
        else if (string.Equals(preferredTypeCode, "MY_PHAM", StringComparison.OrdinalIgnoreCase))
        {
            found = await TryOpenBeautyFactsV2Async(cleaned, tried, notices, cancellationToken);
            if (found is null)
                found = await TryUpcItemDbAsync(cleaned, tried, notices, cancellationToken);
        }
        else
        {
            // Auto mode: unified OFF v3 (?product_type=all), then OBF v2, OPF v2, and UPCitemdb fallback
            found = await TryOpenFoodFactsUnifiedV3Async(cleaned, tried, notices, cancellationToken);
            if (found is null)
                found = await TryOpenBeautyFactsV2Async(cleaned, tried, notices, cancellationToken);
            if (found is null)
                found = await TryOpenProductsFactsV2Async(cleaned, tried, notices, cancellationToken);
            if (found is null)
                found = await TryUpcItemDbAsync(cleaned, tried, notices, cancellationToken);
        }

        var result = new ExternalBarcodeLookupResult(found is not null, found, tried, notices);

        // Cache found results or clean misses; do not cache transient errors (network/timeout/429/5xx)
        if (found is not null)
        {
            cache.Set(cacheKey, result, TimeSpan.FromMinutes(30));
        }
        else if (notices.Count == 0)
        {
            cache.Set(cacheKey, result, TimeSpan.FromMinutes(5));
        }

        return result;
    }

    private async Task<ExternalBarcodeProduct?> TryOpenFoodFactsUnifiedV3Async(
        string barcode, List<string> tried, List<string> notices, CancellationToken ct)
    {
        const string sourceLabel = "Open Food Facts v3 (Chung)";
        if (!TryAcquireSlot("off_family", OffFamilyLimitPerMinute))
        {
            notices.Add($"{sourceLabel}: tạm đạt giới hạn nội bộ ({OffFamilyLimitPerMinute} lượt/phút) để tránh lỗi 503.");
            return null;
        }

        tried.Add(sourceLabel);
        var url = $"{OpenFoodFactsBaseUrl}/api/v3/product/{Uri.EscapeDataString(barcode)}?product_type=all&fields=product_name,product_name_vi,brands,countries,ingredients_text,ingredients_text_vi,ingredients_text_en,image_front_small_url,categories,product_type";
        using var doc = await GetJsonAsync(url, sourceLabel, notices, ct);
        if (doc is null) return null;

        var root = doc.RootElement;
        var statusStr = GetString(root, "status");
        if (!string.Equals(statusStr, "success", StringComparison.OrdinalIgnoreCase))
            return null;
        if (!root.TryGetProperty("product", out var prod) || prod.ValueKind != JsonValueKind.Object)
            return null;

        var rawType = GetString(prod, "product_type")?.ToLowerInvariant();
        var (detectedType, sourceCode, sourceName, sourceHost) = rawType switch
        {
            "beauty" => ("MY_PHAM", "OPEN_BEAUTY_FACTS", "Open Beauty Facts (qua OFF v3)", OpenBeautyFactsBaseUrl),
            "food" => ("THUC_PHAM", "OPEN_FOOD_FACTS", "Open Food Facts", OpenFoodFactsBaseUrl),
            "product" => ((string?)null, "OPEN_PRODUCTS_FACTS", "Open Products Facts (qua OFF v3)", OpenProductsFactsBaseUrl),
            _ => ((string?)null, "OPEN_FOOD_FACTS", "Open Food Facts v3", OpenFoodFactsBaseUrl)
        };

        return BuildOpenFactsProduct(barcode, prod, sourceCode, sourceName, $"{sourceHost}/product/{Uri.EscapeDataString(barcode)}", detectedType);
    }

    private Task<ExternalBarcodeProduct?> TryOpenFoodFactsV2Async(
        string barcode, List<string> tried, List<string> notices, CancellationToken ct) =>
        TryOpenFactsV2HostAsync(
            barcode,
            OpenFoodFactsBaseUrl,
            "OPEN_FOOD_FACTS",
            "Open Food Facts",
            "THUC_PHAM",
            tried,
            notices,
            ct);

    private Task<ExternalBarcodeProduct?> TryOpenBeautyFactsV2Async(
        string barcode, List<string> tried, List<string> notices, CancellationToken ct) =>
        TryOpenFactsV2HostAsync(
            barcode,
            OpenBeautyFactsBaseUrl,
            "OPEN_BEAUTY_FACTS",
            "Open Beauty Facts",
            "MY_PHAM",
            tried,
            notices,
            ct);

    private Task<ExternalBarcodeProduct?> TryOpenProductsFactsV2Async(
        string barcode, List<string> tried, List<string> notices, CancellationToken ct) =>
        TryOpenFactsV2HostAsync(
            barcode,
            OpenProductsFactsBaseUrl,
            "OPEN_PRODUCTS_FACTS",
            "Open Products Facts",
            null,
            tried,
            notices,
            ct);

    private async Task<ExternalBarcodeProduct?> TryOpenFactsV2HostAsync(
        string barcode,
        string host,
        string sourceCode,
        string sourceName,
        string? detectedType,
        List<string> tried,
        List<string> notices,
        CancellationToken ct)
    {
        if (!TryAcquireSlot("off_family", OffFamilyLimitPerMinute))
        {
            notices.Add($"{sourceName}: tạm đạt giới hạn nội bộ ({OffFamilyLimitPerMinute} lượt/phút) để tránh lỗi 503.");
            return null;
        }

        tried.Add(sourceName);
        // Intentionally fetch only raw ingredients_text (never experimental analysis tags from Open Beauty Facts)
        var url = $"{host}/api/v2/product/{Uri.EscapeDataString(barcode)}.json?fields=product_name,product_name_vi,brands,countries,ingredients_text,ingredients_text_vi,ingredients_text_en,image_front_small_url,categories";
        using var doc = await GetJsonAsync(url, sourceName, notices, ct);
        if (doc is null) return null;

        var root = doc.RootElement;
        var isOk = root.TryGetProperty("status", out var statusEl)
            && ((statusEl.ValueKind == JsonValueKind.Number && statusEl.TryGetInt32(out var status) && status == 1)
                || (statusEl.ValueKind == JsonValueKind.String && string.Equals(statusEl.GetString()?.Trim(), "1", StringComparison.Ordinal)));
        if (!isOk)
            return null;
        if (!root.TryGetProperty("product", out var prod) || prod.ValueKind != JsonValueKind.Object)
            return null;

        return BuildOpenFactsProduct(barcode, prod, sourceCode, sourceName, $"{host}/product/{Uri.EscapeDataString(barcode)}", detectedType);
    }

    private async Task<ExternalBarcodeProduct?> TryUpcItemDbAsync(
        string barcode, List<string> tried, List<string> notices, CancellationToken ct)
    {
        const string sourceName = "UPCitemdb (Dự phòng)";
        if (!TryAcquireSlot("upcitemdb", UpcItemDbLimitPerMinute))
        {
            notices.Add($"{sourceName}: tạm đạt giới hạn miễn phí ({UpcItemDbLimitPerMinute} lượt/phút).");
            return null;
        }

        tried.Add(sourceName);
        var url = $"{UpcItemDbLookupUrl}?upc={Uri.EscapeDataString(barcode)}";
        using var doc = await GetJsonAsync(url, sourceName, notices, ct);
        if (doc is null) return null;

        var root = doc.RootElement;
        if (!root.TryGetProperty("items", out var items) || items.ValueKind != JsonValueKind.Array || items.GetArrayLength() == 0)
            return null;

        var item = items[0];
        var title = GetString(item, "title") ?? $"Sản phẩm {barcode}";
        var brand = GetString(item, "brand");
        var category = GetString(item, "category");
        string? imageUrl = null;
        if (item.TryGetProperty("images", out var imgs) && imgs.ValueKind == JsonValueKind.Array)
        {
            foreach (var img in imgs.EnumerateArray())
            {
                if (img.ValueKind == JsonValueKind.String)
                {
                    var candidate = img.GetString();
                    if (!string.IsNullOrWhiteSpace(candidate) && candidate.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    {
                        imageUrl = candidate;
                        break;
                    }
                }
            }
        }

        var detectedType = GuessProductTypeFromCategory(category);
        return new ExternalBarcodeProduct(
            Barcode: barcode,
            ProductName: title,
            Brand: brand,
            Origin: null,
            IngredientText: null, // UPCitemdb trial does not provide ingredient lists
            ImageUrl: imageUrl,
            Categories: category,
            SourceCode: "UPCITEMDB",
            SourceName: "UPCitemdb",
            SourceUrl: "https://www.upcitemdb.com/",
            DetectedProductType: detectedType,
            IdentityOnly: true);
    }

    private async Task<JsonDocument?> GetJsonAsync(string url, string sourceLabel, List<string> notices, CancellationToken ct)
    {
        try
        {
            using var response = await httpClient.GetAsync(url, ct);
            if (response.StatusCode == HttpStatusCode.NotFound) return null;
            if (response.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.ServiceUnavailable)
            {
                notices.Add($"{sourceLabel} đang giới hạn lượt truy cập (HTTP {(int)response.StatusCode}). Vui lòng thử lại sau ít phút.");
                return null;
            }
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("{Source} returned HTTP {Status} for {Url}", sourceLabel, response.StatusCode, url);
                notices.Add($"{sourceLabel} tạm thời gặp sự cố (HTTP {(int)response.StatusCode}).");
                return null;
            }

            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            return await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            notices.Add($"{sourceLabel}: hết thời gian chờ phản hồi.");
            return null;
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Network error calling {Source}", sourceLabel);
            notices.Add($"{sourceLabel}: không thể kết nối mạng.");
            return null;
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Invalid JSON from {Source}", sourceLabel);
            notices.Add($"{sourceLabel}: dữ liệu phản hồi không hợp lệ.");
            return null;
        }
    }

    private static ExternalBarcodeProduct BuildOpenFactsProduct(
        string barcode,
        JsonElement prod,
        string sourceCode,
        string sourceName,
        string sourceUrl,
        string? detectedType)
    {
        var name = FirstNonEmpty(GetString(prod, "product_name_vi"), GetString(prod, "product_name")) ?? $"Sản phẩm {barcode}";
        var ingredients = FirstNonEmpty(
            GetString(prod, "ingredients_text_vi"),
            GetString(prod, "ingredients_text"),
            GetString(prod, "ingredients_text_en"));
        var imageUrl = GetString(prod, "image_front_small_url");
        if (!string.IsNullOrWhiteSpace(imageUrl) && !imageUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            imageUrl = null;

        return new ExternalBarcodeProduct(
            Barcode: barcode,
            ProductName: name,
            Brand: GetString(prod, "brands"),
            Origin: GetString(prod, "countries"),
            IngredientText: ingredients,
            ImageUrl: imageUrl,
            Categories: GetString(prod, "categories"),
            SourceCode: sourceCode,
            SourceName: sourceName,
            SourceUrl: sourceUrl,
            DetectedProductType: detectedType,
            IdentityOnly: string.IsNullOrWhiteSpace(ingredients));
    }

    private static string? GuessProductTypeFromCategory(string? category)
    {
        if (string.IsNullOrWhiteSpace(category)) return null;
        var lower = category.ToLowerInvariant();
        if (lower.Contains("beauty") || lower.Contains("cosmetic") || lower.Contains("skin") || lower.Contains("shampoo") || lower.Contains("cream") || lower.Contains("serum") || lower.Contains("lotion"))
            return "MY_PHAM";
        if (lower.Contains("food") || lower.Contains("beverage") || lower.Contains("drink") || lower.Contains("snack") || lower.Contains("grocery") || lower.Contains("candy") || lower.Contains("milk"))
            return "THUC_PHAM";
        return null;
    }

    private static bool TryAcquireSlot(string bucket, int limitPerMinute)
    {
        var now = DateTimeOffset.UtcNow;
        var cutoff = now.AddMinutes(-1);
        lock (RateLock)
        {
            var queue = RateWindows.GetOrAdd(bucket, _ => new Queue<DateTimeOffset>());
            while (queue.Count > 0 && queue.Peek() < cutoff)
                queue.Dequeue();
            if (queue.Count >= limitPerMinute)
                return false;
            queue.Enqueue(now);
            return true;
        }
    }

    private static string? GetString(JsonElement obj, string property)
        => obj.TryGetProperty(property, out var el) && el.ValueKind == JsonValueKind.String
            ? el.GetString()?.Trim()
            : null;

    private static string? FirstNonEmpty(params string?[] values)
        => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));

    [GeneratedRegex(@"^[0-9A-Za-z\-]{4,32}$")]
    private static partial Regex ValidBarcode();
}
