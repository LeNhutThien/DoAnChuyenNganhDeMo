namespace webTraCuuSanPhamAnToan.Services;

public static class PrivateImageStorageService
{
    public const int MaxImages = 5;
    public const long MaxFileSizeBytes = 5 * 1024 * 1024;
    public static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    public static async Task<string?> ValidateImagesAsync(IReadOnlyList<IFormFile> files, CancellationToken cancellationToken)
    {
        if (files.Count > MaxImages)
            return $"Chỉ được tải lên tối đa {MaxImages} ảnh.";

        foreach (var file in files)
        {
            var ext = Path.GetExtension(file.FileName);
            if (!AllowedExtensions.Contains(ext))
                return $"Định dạng tệp \"{file.FileName}\" không hợp lệ (chỉ nhận JPG, PNG, WEBP).";

            if (file.Length > MaxFileSizeBytes)
                return $"Ảnh \"{file.FileName}\" vượt quá giới hạn 5 MB.";

            if (!await HasValidImageSignatureAsync(file, cancellationToken))
                return $"Nội dung tệp \"{file.FileName}\" không phải ảnh hợp lệ.";
        }

        return null;
    }

    public static async Task<bool> HasValidImageSignatureAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        if (read < 8) return false;

        // JPEG: FF D8 FF
        if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) return true;
        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
            && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A) return true;
        // WEBP: RIFF....WEBP
        if (read >= 12 && header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F'
            && header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P') return true;

        return false;
    }

    public static string GetPrivateUploadRoot(IWebHostEnvironment environment) =>
        Path.GetFullPath(Path.Combine(environment.ContentRootPath, "App_Data", "private_uploads"));
}
