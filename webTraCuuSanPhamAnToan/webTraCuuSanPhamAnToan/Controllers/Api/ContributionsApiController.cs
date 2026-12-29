using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Api;
using webTraCuuSanPhamAnToan.Models.Entities;
using webTraCuuSanPhamAnToan.Services;

namespace webTraCuuSanPhamAnToan.Controllers.Api;

[Route("api/contributions")]
[Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public sealed class ContributionsApiController(AppDbContext db, IWebHostEnvironment environment) : ApiControllerBase
{
    [HttpPost("")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    public async Task<IActionResult> Create([FromForm] CreateContributionForm form, CancellationToken cancellationToken)
    {
        var normalizedType = form.LoaiSanPham.Trim().ToUpperInvariant();
        var productType = await db.LoaiSanPhams.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TenLoai == normalizedType, cancellationToken);
        if (productType is null)
            return BadRequestError("Loại sản phẩm không hợp lệ (chỉ hỗ trợ THUC_PHAM hoặc MY_PHAM).", "INVALID_PRODUCT_TYPE");

        var categoryExists = await db.DanhMucs.AsNoTracking()
            .AnyAsync(x => x.MaDanhMuc == form.MaDanhMuc && x.MaLoai == productType.MaLoai, cancellationToken);
        if (!categoryExists)
            return BadRequestError("Danh mục không tồn tại hoặc không thuộc loại sản phẩm đã chọn.", "INVALID_CATEGORY");

        var files = (form.Images ?? []).Where(f => f is { Length: > 0 }).ToList();
        var imageError = await PrivateImageStorageService.ValidateImagesAsync(files, cancellationToken);
        if (imageError is not null)
            return BadRequestError(imageError, "INVALID_IMAGE");

        var userId = CurrentUserId();
        var contribution = new DongGopSanPham
        {
            MaTaiKhoan = userId,
            MaVach = EmptyToNull(form.MaVach),
            TenSanPham = form.TenSanPham.Trim(),
            MaLoai = productType.MaLoai,
            MaDanhMuc = form.MaDanhMuc,
            ThuongHieu = EmptyToNull(form.ThuongHieu),
            NhaSanXuat = EmptyToNull(form.NhaSanXuat),
            XuatXu = EmptyToNull(form.XuatXu),
            NoiDungOCR = EmptyToNull(form.NguyenVanThanhPhan),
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
                var uploadRoot = PrivateImageStorageService.GetPrivateUploadRoot(environment);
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

        return CreatedResponse(new CreateContributionResponseDto
        {
            ContributionId = contribution.MaDongGop,
            Status = contribution.TrangThai,
            UploadedImageCount = files.Count,
            SubmittedAt = contribution.NgayGui
        }, "Đã gửi đóng góp sản phẩm thành công! Quản trị viên sẽ kiểm duyệt trước khi công khai.");
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyContributions(CancellationToken cancellationToken)
    {
        var userId = CurrentUserId();
        var items = await db.DongGopSanPhams.AsNoTracking()
            .Where(x => x.MaTaiKhoan == userId)
            .OrderByDescending(x => x.NgayGui)
            .ToListAsync(cancellationToken);

        var types = await db.LoaiSanPhams.AsNoTracking().ToDictionaryAsync(x => x.MaLoai, x => x.TenLoai, cancellationToken);
        var categories = await db.DanhMucs.AsNoTracking().ToDictionaryAsync(x => x.MaDanhMuc, x => x.TenDanhMuc, cancellationToken);
        var ids = items.Select(x => x.MaDongGop).ToList();

        var imageCounts = ids.Count == 0
            ? new Dictionary<long, int>()
            : await db.HinhAnhSanPhams.AsNoTracking()
                .Where(x => ids.Contains(x.MaDongGop))
                .GroupBy(x => x.MaDongGop)
                .ToDictionaryAsync(g => g.Key, g => g.Count(), cancellationToken);

        var reviews = ids.Count == 0
            ? new Dictionary<long, KiemDuyet>()
            : await db.KiemDuyets.AsNoTracking()
                .Where(x => ids.Contains(x.MaDongGop))
                .GroupBy(x => x.MaDongGop)
                .ToDictionaryAsync(g => g.Key, g => g.OrderByDescending(r => r.NgayKiemDuyet).First(), cancellationToken);

        var dtos = items.Select(x =>
        {
            reviews.TryGetValue(x.MaDongGop, out var review);
            return new ContributionItemDto
            {
                Id = x.MaDongGop,
                Barcode = x.MaVach,
                ProductName = x.TenSanPham,
                ProductTypeId = x.MaLoai,
                ProductTypeCode = types.GetValueOrDefault(x.MaLoai, ""),
                CategoryId = x.MaDanhMuc,
                CategoryName = categories.GetValueOrDefault(x.MaDanhMuc, ""),
                Brand = x.ThuongHieu,
                Manufacturer = x.NhaSanXuat,
                Origin = x.XuatXu,
                RawIngredients = x.NoiDungOCR,
                Status = x.TrangThai,
                SubmittedAt = x.NgayGui,
                ImageCount = imageCounts.GetValueOrDefault(x.MaDongGop, 0),
                RejectionReason = review?.LyDo,
                ApprovedProductId = review?.MaSanPham,
                ReviewedAt = review?.NgayKiemDuyet
            };
        }).ToList();

        return OkResponse(dtos, "Lấy danh sách đóng góp của bạn thành công.");
    }

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
