using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Entities;
using webTraCuuSanPhamAnToan.Models.ViewModels;
using webTraCuuSanPhamAnToan.Services;

namespace webTraCuuSanPhamAnToan.Controllers;

[Authorize(Roles = "ADMIN,EXPERT")]
[Route("admin/products")]
public sealed class ProductsController(AppDbContext db) : WebBaseController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, long? productTypeId, long? categoryId, CancellationToken cancellationToken)
    {
        var query = db.SanPhams.AsNoTracking().Include(x => x.LoaiSanPham).Include(x => x.DanhMuc).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = search.Trim();
            query = query.Where(x => x.TenSanPham.Contains(value) || (x.MaVach != null && x.MaVach.Contains(value)));
        }
        if (productTypeId.HasValue) query = query.Where(x => x.MaLoai == productTypeId.Value);
        if (categoryId.HasValue) query = query.Where(x => x.MaDanhMuc == categoryId.Value);

        ViewBag.Search = search;
        ViewBag.ProductTypeId = new SelectList(await db.LoaiSanPhams.AsNoTracking().ToListAsync(cancellationToken), "MaLoai", "TenLoai", productTypeId);
        ViewBag.CategoryId = new SelectList(await db.DanhMucs.AsNoTracking().ToListAsync(cancellationToken), "MaDanhMuc", "TenDanhMuc", categoryId);
        return View(await query.OrderBy(x => x.TenSanPham).ToListAsync(cancellationToken));
    }

    [HttpGet("create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) => View("Form", await PrepareForm(new ProductFormViewModel(), cancellationToken));

    [HttpPost("create")]
    public async Task<IActionResult> Create(ProductFormViewModel model, CancellationToken cancellationToken)
    {
        var barcode = EmptyToNull(model.MaVach);
        if (barcode is not null && await db.SanPhams.AnyAsync(x => x.MaVach == barcode, cancellationToken))
            ModelState.AddModelError(nameof(model.MaVach), "Mã vạch này đã được gán cho sản phẩm khác.");
        await ValidateCategory(model, cancellationToken);
        if (!ModelState.IsValid) return View("Form", await PrepareForm(model, cancellationToken));

        var product = new SanPham
        {
            TenSanPham = model.TenSanPham.Trim(),
            MaLoai = model.MaLoai,
            MaDanhMuc = model.MaDanhMuc,
            MaVach = barcode,
            ThuongHieu = EmptyToNull(model.ThuongHieu),
            NhaSanXuat = EmptyToNull(model.NhaSanXuat),
            XuatXu = EmptyToNull(model.XuatXu),
            MoTa = model.MoTa,
            NguyenVanThanhPhan = model.NguyenVanThanhPhan,
            NgayTao = DateTime.UtcNow
        };
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.SanPhams.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        await SaveIngredients(product.MaSanPham, model.SelectedIngredients, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["Success"] = "Đã thêm sản phẩm.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("{id:long}/edit")]
    public async Task<IActionResult> Edit(long id, CancellationToken cancellationToken)
    {
        var product = await db.SanPhams.AsNoTracking().Include(x => x.ThanhPhans).SingleOrDefaultAsync(x => x.MaSanPham == id, cancellationToken);
        if (product is null) return NotFound();
        var model = new ProductFormViewModel
        {
            MaSanPham = product.MaSanPham,
            TenSanPham = product.TenSanPham,
            MaLoai = product.MaLoai,
            MaDanhMuc = product.MaDanhMuc,
            MaVach = product.MaVach,
            ThuongHieu = product.ThuongHieu,
            NhaSanXuat = product.NhaSanXuat,
            XuatXu = product.XuatXu,
            MoTa = product.MoTa,
            NguyenVanThanhPhan = product.NguyenVanThanhPhan,
            SelectedIngredients = product.ThanhPhans.Select(x => x.MaThanhPhan).ToList()
        };
        return View("Form", await PrepareForm(model, cancellationToken));
    }

    [HttpPost("{id:long}/edit")]
    public async Task<IActionResult> Edit(long id, ProductFormViewModel model, CancellationToken cancellationToken)
    {
        var product = await db.SanPhams.Include(x => x.ThanhPhans).SingleOrDefaultAsync(x => x.MaSanPham == id, cancellationToken);
        if (product is null) return NotFound();
        var barcode = EmptyToNull(model.MaVach);
        if (barcode is not null && await db.SanPhams.AnyAsync(x => x.MaSanPham != id && x.MaVach == barcode, cancellationToken))
            ModelState.AddModelError(nameof(model.MaVach), "Mã vạch này đã được gán cho sản phẩm khác.");
        await ValidateCategory(model, cancellationToken);
        if (!ModelState.IsValid) return View("Form", await PrepareForm(model, cancellationToken));

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        product.TenSanPham = model.TenSanPham.Trim();
        product.MaLoai = model.MaLoai;
        product.MaDanhMuc = model.MaDanhMuc;
        product.MaVach = barcode;
        product.ThuongHieu = EmptyToNull(model.ThuongHieu);
        product.NhaSanXuat = EmptyToNull(model.NhaSanXuat);
        product.XuatXu = EmptyToNull(model.XuatXu);
        product.MoTa = model.MoTa;
        product.NguyenVanThanhPhan = model.NguyenVanThanhPhan;
        product.NgayCapNhat = DateTime.UtcNow;
        await SaveIngredients(id, model.SelectedIngredients, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["Success"] = "Đã cập nhật sản phẩm.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:long}/deactivate")]
    public async Task<IActionResult> Deactivate(long id, CancellationToken cancellationToken)
    {
        var product = await db.SanPhams.FindAsync([id], cancellationToken);
        if (product is null) return NotFound();
        product.TrangThai = "NGUNG_HOAT_DONG";
        product.NgayCapNhat = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã ngừng hoạt động sản phẩm.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<ProductFormViewModel> PrepareForm(ProductFormViewModel model, CancellationToken cancellationToken)
    {
        model.ProductTypes = await db.LoaiSanPhams.AsNoTracking().OrderBy(x => x.TenLoai)
            .Select(x => new SelectListItem(x.TenLoai, x.MaLoai.ToString())).ToListAsync(cancellationToken);
        model.Categories = await db.DanhMucs.AsNoTracking().OrderBy(x => x.TenDanhMuc)
            .Select(x => new SelectListItem(x.TenDanhMuc, x.MaDanhMuc.ToString())).ToListAsync(cancellationToken);
        model.Ingredients = await db.ThanhPhans.AsNoTracking().Where(x => x.TrangThai == "HOAT_DONG").OrderBy(x => x.TenThanhPhan)
            .Select(x => new SelectListItem(x.TenThanhPhan, x.MaThanhPhan.ToString(), model.SelectedIngredients.Contains(x.MaThanhPhan))).ToListAsync(cancellationToken);
        return model;
    }

    private async Task ValidateCategory(ProductFormViewModel model, CancellationToken cancellationToken)
    {
        if (!await db.DanhMucs.AnyAsync(x => x.MaDanhMuc == model.MaDanhMuc && x.MaLoai == model.MaLoai, cancellationToken))
            ModelState.AddModelError(nameof(model.MaDanhMuc), "Danh mục không thuộc loại sản phẩm đã chọn.");
        var selectedIds = model.SelectedIngredients.Distinct().ToArray();
        if (selectedIds.Length != 0 && await db.ThanhPhans.CountAsync(x => selectedIds.Contains(x.MaThanhPhan) && x.TrangThai == "HOAT_DONG", cancellationToken) != selectedIds.Length)
            ModelState.AddModelError(nameof(model.SelectedIngredients), "Danh sách thành phần có mục không hợp lệ hoặc đã ngừng hoạt động.");
    }

    private async Task SaveIngredients(long productId, IEnumerable<long> selectedIds, CancellationToken cancellationToken)
    {
        var desiredIds = selectedIds.Distinct().ToArray();
        var existing = await db.SanPhamThanhPhans.Where(x => x.MaSanPham == productId).ToListAsync(cancellationToken);
        db.SanPhamThanhPhans.RemoveRange(existing.Where(x => !desiredIds.Contains(x.MaThanhPhan)));
        for (var index = 0; index < desiredIds.Length; index++)
        {
            var link = existing.FirstOrDefault(x => x.MaThanhPhan == desiredIds[index]);
            if (link is null)
                db.SanPhamThanhPhans.Add(new SanPhamThanhPhan { MaSanPham = productId, MaThanhPhan = desiredIds[index], ViTri = index + 1 });
            else
                link.ViTri = index + 1;
        }
    }

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
