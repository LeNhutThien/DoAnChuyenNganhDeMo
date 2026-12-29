using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Entities;
using webTraCuuSanPhamAnToan.Models.ViewModels;

namespace webTraCuuSanPhamAnToan.Controllers;

[Authorize(Roles = "ADMIN")]
[Route("admin/contributions")]
public sealed class ContributionsController(AppDbContext db, IWebHostEnvironment environment) : WebBaseController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var contributions = await db.DongGopSanPhams.AsNoTracking()
            .Where(x => x.TrangThai == "CHO_DUYET")
            .OrderBy(x => x.NgayGui)
            .ToListAsync(cancellationToken);
        var accounts = await db.TaiKhoans.AsNoTracking().ToDictionaryAsync(x => x.MaTaiKhoan, x => x.HoTen, cancellationToken);
        ViewBag.Accounts = accounts;
        return View(contributions);
    }

    [HttpGet("{id:long}/review")]
    public async Task<IActionResult> Review(long id, CancellationToken cancellationToken)
    {
        var contribution = await db.DongGopSanPhams.SingleOrDefaultAsync(x => x.MaDongGop == id && x.TrangThai == "CHO_DUYET", cancellationToken);
        if (contribution is null) return NotFound();
        var model = new ContributionReviewViewModel
        {
            Id = contribution.MaDongGop,
            SubmittedBy = await db.TaiKhoans.Where(x => x.MaTaiKhoan == contribution.MaTaiKhoan).Select(x => x.HoTen).SingleAsync(cancellationToken),
            Barcode = contribution.MaVach,
            ProductName = contribution.TenSanPham,
            ProductTypeId = contribution.MaLoai,
            CategoryId = contribution.MaDanhMuc,
            Brand = contribution.ThuongHieu,
            Manufacturer = contribution.NhaSanXuat,
            Origin = contribution.XuatXu,
            OcrText = contribution.NoiDungOCR,
            Images = await db.HinhAnhSanPhams.Where(x => x.MaDongGop == id).Select(x => new ContributionImageViewModel { Id = x.MaHinhAnh, Kind = x.LoaiAnh ?? "Ảnh sản phẩm" }).ToListAsync(cancellationToken)
        };
        return View(await Prepare(model, cancellationToken));
    }

    [HttpPost("{id:long}/review")]
    public async Task<IActionResult> Review(long id, ContributionReviewViewModel model, string decision, CancellationToken cancellationToken)
    {
        var contribution = await db.DongGopSanPhams.SingleOrDefaultAsync(x => x.MaDongGop == id && x.TrangThai == "CHO_DUYET", cancellationToken);
        if (contribution is null) return NotFound();
        if (decision is not ("APPROVE" or "REJECT")) return BadRequest();
        if (decision == "REJECT" && string.IsNullOrWhiteSpace(model.RejectionReason))
            ModelState.AddModelError(nameof(model.RejectionReason), "Cần ghi lý do từ chối.");
        if (decision == "APPROVE" && !await db.DanhMucs.AnyAsync(x => x.MaDanhMuc == model.CategoryId && x.MaLoai == model.ProductTypeId, cancellationToken))
            ModelState.AddModelError(nameof(model.CategoryId), "Danh mục không thuộc loại sản phẩm đã chọn.");
        if (decision == "APPROVE" && string.IsNullOrWhiteSpace(model.ProductName))
            ModelState.AddModelError(nameof(model.ProductName), "Tên sản phẩm là bắt buộc.");
        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.SubmittedBy = await db.TaiKhoans.Where(x => x.MaTaiKhoan == contribution.MaTaiKhoan)
                .Select(x => x.HoTen).SingleAsync(cancellationToken);
            model.Images = await db.HinhAnhSanPhams.Where(x => x.MaDongGop == id).Select(x => new ContributionImageViewModel { Id = x.MaHinhAnh, Kind = x.LoaiAnh ?? "Ảnh sản phẩm" }).ToListAsync(cancellationToken);
            return View(await Prepare(model, cancellationToken));
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        long? productId = null;
        if (decision == "APPROVE")
        {
            var barcode = string.IsNullOrWhiteSpace(model.Barcode) ? null : model.Barcode.Trim();
            var product = barcode is null ? null : await db.SanPhams.SingleOrDefaultAsync(x => x.MaVach == barcode, cancellationToken);
            product ??= new SanPham();
            product.MaLoai = model.ProductTypeId;
            product.MaDanhMuc = model.CategoryId;
            product.MaVach = barcode;
            product.TenSanPham = model.ProductName.Trim();
            product.ThuongHieu = model.Brand;
            product.NhaSanXuat = model.Manufacturer;
            product.XuatXu = model.Origin;
            product.NguyenVanThanhPhan = model.OcrText;
            product.NguonDuLieu = "DONG_GOP";
            product.TrangThai = "DANG_HOAT_DONG";
            product.TrangThaiXacMinh = "DA_XAC_MINH";
            product.NgayCapNhat = DateTime.UtcNow;
            if (product.MaSanPham == 0) db.SanPhams.Add(product);
            await db.SaveChangesAsync(cancellationToken);
            productId = product.MaSanPham;
            contribution.TrangThai = "DA_DUYET";
        }
        else
        {
            contribution.TrangThai = "TU_CHOI";
        }

        var reviewerId = long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        db.KiemDuyets.Add(new KiemDuyet
        {
            MaDongGop = id,
            MaAdmin = reviewerId,
            KetQua = decision == "APPROVE" ? "DA_DUYET" : "TU_CHOI",
            LyDo = decision == "REJECT" ? model.RejectionReason!.Trim() : null,
            MaSanPham = productId,
            NgayKiemDuyet = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["Success"] = decision == "APPROVE" ? "Đã duyệt đóng góp và cập nhật sản phẩm." : "Đã từ chối đóng góp.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("{id:long}/images/{imageId:long}")]
    public async Task<IActionResult> Image(long id, long imageId, CancellationToken cancellationToken)
    {
        var image = await db.HinhAnhSanPhams.AsNoTracking()
            .SingleOrDefaultAsync(x => x.MaHinhAnh == imageId && x.MaDongGop == id, cancellationToken);
        if (image is null) return NotFound();
        var uploadRoot = Path.GetFullPath(Path.Combine(environment.ContentRootPath, "App_Data", "private_uploads"));
        var filePath = Path.GetFullPath(Path.Combine(uploadRoot, image.DuongDan));
        if (!filePath.StartsWith(uploadRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return BadRequest("Đường dẫn ảnh không hợp lệ.");
        if (!System.IO.File.Exists(filePath)) return NotFound();
        var contentType = Path.GetExtension(filePath).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };
        return PhysicalFile(filePath, contentType);
    }

    private async Task<ContributionReviewViewModel> Prepare(ContributionReviewViewModel model, CancellationToken cancellationToken)
    {
        model.ProductTypes = await db.LoaiSanPhams.AsNoTracking().OrderBy(x => x.TenLoai)
            .Select(x => new SelectListItem(x.TenLoai, x.MaLoai.ToString())).ToListAsync(cancellationToken);
        model.Categories = await db.DanhMucs.AsNoTracking().OrderBy(x => x.TenDanhMuc)
            .Select(x => new SelectListItem(x.TenDanhMuc, x.MaDanhMuc.ToString())).ToListAsync(cancellationToken);
        return model;
    }
}
