using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Entities;
using webTraCuuSanPhamAnToan.Models.ViewModels;

namespace webTraCuuSanPhamAnToan.Controllers;

[Authorize]
[Route("contributions")]
public sealed class UserContributionsController(AppDbContext db, IWebHostEnvironment environment) : WebBaseController
{
    private const int MaxImages = 5;
    private const long MaxFileSizeBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".webp" };

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var items = await db.DongGopSanPhams.AsNoTracking()
            .Where(x => x.MaTaiKhoan == userId)
            .OrderByDescending(x => x.NgayGui)
            .ToListAsync(cancellationToken);

        var types = await db.LoaiSanPhams.AsNoTracking().ToDictionaryAsync(x => x.MaLoai, x => x.TenLoai, cancellationToken);
        var categories = await db.DanhMucs.AsNoTracking().ToDictionaryAsync(x => x.MaDanhMuc, x => x.TenDanhMuc, cancellationToken);
        var ids = items.Select(x => x.MaDongGop).ToList();
        var imageCounts = await db.HinhAnhSanPhams.AsNoTracking()
            .Where(x => ids.Contains(x.MaDongGop))
            .GroupBy(x => x.MaDongGop)
            .ToDictionaryAsync(g => g.Key, g => g.Count(), cancellationToken);
        var reviews = await db.KiemDuyets.AsNoTracking()
            .Where(x => ids.Contains(x.MaDongGop))
            .GroupBy(x => x.MaDongGop)
            .ToDictionaryAsync(g => g.Key, g => g.OrderByDescending(r => r.NgayKiemDuyet).First(), cancellationToken);

        var viewModel = items.Select(x =>
        {
            reviews.TryGetValue(x.MaDongGop, out var review);
            var typeName = types.GetValueOrDefault(x.MaLoai, "");
            return new UserContributionItemViewModel
            {
                Id = x.MaDongGop,
                ProductName = x.TenSanPham,
                Barcode = x.MaVach,
                ProductTypeName = typeName == "THUC_PHAM" ? "Thực phẩm" : typeName == "MY_PHAM" ? "Mỹ phẩm" : typeName,
                CategoryName = categories.GetValueOrDefault(x.MaDanhMuc, ""),
                Status = x.TrangThai,
                SubmittedAt = x.NgayGui,
                ImageCount = imageCounts.GetValueOrDefault(x.MaDongGop, 0),
                RejectionReason = review?.LyDo,
                ApprovedProductId = review?.MaSanPham
            };
        }).ToList();

        return View("~/Views/UserContributions/Index.cshtml", viewModel);
    }

    [HttpGet("create")]
    public async Task<IActionResult> Create(string? barcode, string? productName, string? brand, string? origin, string? ocrText, long? productTypeId, CancellationToken cancellationToken)
    {
        var model = await PrepareFormAsync(new UserContributionFormViewModel
        {
            Barcode = barcode,
            ProductName = productName ?? "",
            Brand = brand,
            Origin = origin,
            OcrText = ocrText,
            ProductTypeId = productTypeId ?? 0
        }, cancellationToken);
        return View("~/Views/UserContributions/Create.cshtml", model);
    }

    [HttpPost("create")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<IActionResult> Create(UserContributionFormViewModel model, CancellationToken cancellationToken)
    {
        if (!await db.LoaiSanPhams.AnyAsync(x => x.MaLoai == model.ProductTypeId, cancellationToken))
            ModelState.AddModelError(nameof(model.ProductTypeId), "Vui lòng chọn loại sản phẩm hợp lệ.");
        if (!await db.DanhMucs.AnyAsync(x => x.MaDanhMuc == model.CategoryId && x.MaLoai == model.ProductTypeId, cancellationToken))
            ModelState.AddModelError(nameof(model.CategoryId), "Danh mục không thuộc loại sản phẩm đã chọn.");

        var files = (model.Images ?? []).Where(f => f is { Length: > 0 }).ToList();
        if (files.Count > MaxImages)
            ModelState.AddModelError(nameof(model.Images), $"Chỉ được tải lên tối đa {MaxImages} ảnh.");

        foreach (var file in files)
        {
            var ext = Path.GetExtension(file.FileName);
            if (!AllowedExtensions.Contains(ext))
            {
                ModelState.AddModelError(nameof(model.Images), $"Định dạng tệp \"{file.FileName}\" không hợp lệ (chỉ nhận JPG, PNG, WEBP).");
                break;
            }
            if (file.Length > MaxFileSizeBytes)
            {
                ModelState.AddModelError(nameof(model.Images), $"Ảnh \"{file.FileName}\" vượt quá giới hạn 5 MB.");
                break;
            }
            if (!await HasValidImageSignatureAsync(file, cancellationToken))
            {
                ModelState.AddModelError(nameof(model.Images), $"Nội dung tệp \"{file.FileName}\" không phải ảnh hợp lệ.");
                break;
            }
        }

        if (!ModelState.IsValid)
            return View("~/Views/UserContributions/Create.cshtml", await PrepareFormAsync(model, cancellationToken));

        var userId = CurrentUserId();
        var contribution = new DongGopSanPham
        {
            MaTaiKhoan = userId,
            MaVach = string.IsNullOrWhiteSpace(model.Barcode) ? null : model.Barcode.Trim(),
            TenSanPham = model.ProductName.Trim(),
            MaLoai = model.ProductTypeId,
            MaDanhMuc = model.CategoryId,
            ThuongHieu = EmptyToNull(model.Brand),
            NhaSanXuat = EmptyToNull(model.Manufacturer),
            XuatXu = EmptyToNull(model.Origin),
            NoiDungOCR = EmptyToNull(model.OcrText),
            TrangThai = "CHO_DUYET",
            NgayGui = DateTime.UtcNow
        };

        var savedPaths = new List<string>();
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            db.DongGopSanPhams.Add(contribution);
            await db.SaveChangesAsync(cancellationToken);

            if (files.Count > 0)
            {
                var uploadRoot = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "App_Data", "private_uploads"));
                Directory.CreateDirectory(uploadRoot);

                foreach (var file in files)
                {
                    var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                    var safeName = $"{contribution.MaDongGop}_{Guid.NewGuid():N}{ext}";
                    var fullPath = Path.Combine(uploadRoot, safeName);
                    await using (var stream = new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        await file.CopyToAsync(stream, cancellationToken);
                    }
                    savedPaths.Add(fullPath);

                    db.HinhAnhSanPhams.Add(new HinhAnhSanPham
                    {
                        MaDongGop = contribution.MaDongGop,
                        DuongDan = safeName,
                        LoaiAnh = "BAO_BI",
                        NgayTaiLen = DateTime.UtcNow
                    });
                }
                await db.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            foreach (var path in savedPaths)
            {
                if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            }
            throw;
        }

        TempData["Success"] = "Đã gửi đóng góp sản phẩm thành công! Quản trị viên sẽ kiểm duyệt trước khi công khai.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<UserContributionFormViewModel> PrepareFormAsync(UserContributionFormViewModel model, CancellationToken cancellationToken)
    {
        model.ProductTypes = await db.LoaiSanPhams.AsNoTracking().OrderBy(x => x.MaLoai)
            .Select(x => new SelectListItem(
                x.TenLoai == "THUC_PHAM" ? "Thực phẩm" : x.TenLoai == "MY_PHAM" ? "Mỹ phẩm" : x.TenLoai,
                x.MaLoai.ToString(),
                model.ProductTypeId == x.MaLoai))
            .ToListAsync(cancellationToken);
        model.Categories = await db.DanhMucs.AsNoTracking().OrderBy(x => x.TenDanhMuc)
            .Select(x => new CategoryOptionViewModel
            {
                Id = x.MaDanhMuc,
                ProductTypeId = x.MaLoai,
                Name = x.TenDanhMuc
            }).ToListAsync(cancellationToken);
        return model;
    }

    private static async Task<bool> HasValidImageSignatureAsync(IFormFile file, CancellationToken cancellationToken)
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

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private long CurrentUserId() => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
