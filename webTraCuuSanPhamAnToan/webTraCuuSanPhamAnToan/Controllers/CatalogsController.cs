using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Entities;
using webTraCuuSanPhamAnToan.Models.ViewModels;

namespace webTraCuuSanPhamAnToan.Controllers;

[Authorize(Roles = "ADMIN")]
[Route("admin/catalogs")]
public sealed class CatalogsController(AppDbContext db) : WebBaseController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var model = new CatalogIndexViewModel
        {
            Categories = await db.DanhMucs.AsNoTracking().OrderBy(x => x.TenDanhMuc).ToListAsync(cancellationToken),
            Allergies = await db.DiUngs.AsNoTracking().OrderBy(x => x.TenDiUng).ToListAsync(cancellationToken),
            WarningTargets = await db.DoiTuongCanhBaos.AsNoTracking().OrderBy(x => x.MaCode).ToListAsync(cancellationToken),
            ProductTypes = await db.LoaiSanPhams.AsNoTracking().ToDictionaryAsync(x => x.MaLoai, x => x.TenLoai, cancellationToken)
        };
        return View(model);
    }

    [HttpGet("categories/create")]
    public async Task<IActionResult> CreateCategory(CancellationToken cancellationToken) =>
        View("CategoryForm", await PrepareCategory(new CategoryFormViewModel(), cancellationToken));

    [HttpPost("categories/create")]
    public async Task<IActionResult> CreateCategory(CategoryFormViewModel model, CancellationToken cancellationToken)
    {
        await ValidateProductType(model, cancellationToken);
        if (!ModelState.IsValid) return View("CategoryForm", await PrepareCategory(model, cancellationToken));
        db.DanhMucs.Add(new DanhMuc { TenDanhMuc = model.Name.Trim(), MaLoai = model.ProductTypeId, MoTa = model.Description });
        await db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã thêm danh mục.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("categories/{id:long}/edit")]
    public async Task<IActionResult> EditCategory(long id, CancellationToken cancellationToken)
    {
        var category = await db.DanhMucs.FindAsync([id], cancellationToken);
        if (category is null) return NotFound();
        return View("CategoryForm", await PrepareCategory(new CategoryFormViewModel
        {
            Id = id, Name = category.TenDanhMuc, ProductTypeId = category.MaLoai, Description = category.MoTa
        }, cancellationToken));
    }

    [HttpPost("categories/{id:long}/edit")]
    public async Task<IActionResult> EditCategory(long id, CategoryFormViewModel model, CancellationToken cancellationToken)
    {
        var category = await db.DanhMucs.FindAsync([id], cancellationToken);
        if (category is null) return NotFound();
        await ValidateProductType(model, cancellationToken);
        if (category.MaLoai != model.ProductTypeId
            && (await db.SanPhams.AnyAsync(x => x.MaDanhMuc == id, cancellationToken)
                || await db.DongGopSanPhams.AnyAsync(x => x.MaDanhMuc == id, cancellationToken)))
            ModelState.AddModelError(nameof(model.ProductTypeId), "Không thể đổi loại khi danh mục đang được sản phẩm hoặc đóng góp sử dụng.");
        if (!ModelState.IsValid) return View("CategoryForm", await PrepareCategory(model, cancellationToken));
        category.TenDanhMuc = model.Name.Trim();
        category.MaLoai = model.ProductTypeId;
        category.MoTa = model.Description;
        await db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã cập nhật danh mục.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("allergies/create")]
    public IActionResult CreateAllergy() => View("AllergyForm", new AllergyFormViewModel());

    [HttpPost("allergies/create")]
    public async Task<IActionResult> CreateAllergy(AllergyFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return View("AllergyForm", model);
        db.DiUngs.Add(new DiUng { TenDiUng = model.Name.Trim(), MoTa = model.Description });
        await db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã thêm nhóm dị ứng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("allergies/{id:long}/edit")]
    public async Task<IActionResult> EditAllergy(long id, CancellationToken cancellationToken)
    {
        var allergy = await db.DiUngs.FindAsync([id], cancellationToken);
        return allergy is null ? NotFound() : View("AllergyForm", new AllergyFormViewModel { Id = id, Name = allergy.TenDiUng, Description = allergy.MoTa });
    }

    [HttpPost("allergies/{id:long}/edit")]
    public async Task<IActionResult> EditAllergy(long id, AllergyFormViewModel model, CancellationToken cancellationToken)
    {
        var allergy = await db.DiUngs.FindAsync([id], cancellationToken);
        if (allergy is null) return NotFound();
        if (!ModelState.IsValid) return View("AllergyForm", model);
        allergy.TenDiUng = model.Name.Trim();
        allergy.MoTa = model.Description;
        await db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã cập nhật nhóm dị ứng.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("warning-targets/create")]
    public IActionResult CreateWarningTarget() => View("WarningTargetForm", new WarningTargetFormViewModel());

    [HttpPost("warning-targets/create")]
    public async Task<IActionResult> CreateWarningTarget(WarningTargetFormViewModel model, CancellationToken cancellationToken)
    {
        await ValidateWarningTarget(model, cancellationToken);
        if (!ModelState.IsValid) return View("WarningTargetForm", model);
        db.DoiTuongCanhBaos.Add(new DoiTuongCanhBao
        {
            MaCode = model.Code.Trim().ToUpperInvariant(),
            TenDoiTuong = model.Name.Trim(),
            LoaiDoiTuong = model.Type,
            MoTa = model.Description
        });
        await db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã thêm đối tượng cảnh báo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("warning-targets/{id:long}/edit")]
    public async Task<IActionResult> EditWarningTarget(long id, CancellationToken cancellationToken)
    {
        var target = await db.DoiTuongCanhBaos.FindAsync([id], cancellationToken);
        return target is null ? NotFound() : View("WarningTargetForm", new WarningTargetFormViewModel
        {
            Id = id, Code = target.MaCode, Name = target.TenDoiTuong, Type = target.LoaiDoiTuong, Description = target.MoTa
        });
    }

    [HttpPost("warning-targets/{id:long}/edit")]
    public async Task<IActionResult> EditWarningTarget(long id, WarningTargetFormViewModel model, CancellationToken cancellationToken)
    {
        var target = await db.DoiTuongCanhBaos.FindAsync([id], cancellationToken);
        if (target is null) return NotFound();
        await ValidateWarningTarget(model, cancellationToken, id);
        if (!ModelState.IsValid) return View("WarningTargetForm", model);
        target.MaCode = model.Code.Trim().ToUpperInvariant();
        target.TenDoiTuong = model.Name.Trim();
        target.LoaiDoiTuong = model.Type;
        target.MoTa = model.Description;
        await db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã cập nhật đối tượng cảnh báo.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<CategoryFormViewModel> PrepareCategory(CategoryFormViewModel model, CancellationToken cancellationToken)
    {
        model.ProductTypes = await db.LoaiSanPhams.AsNoTracking().OrderBy(x => x.TenLoai)
            .Select(x => new SelectListItem(x.TenLoai, x.MaLoai.ToString())).ToListAsync(cancellationToken);
        return model;
    }

    private async Task ValidateProductType(CategoryFormViewModel model, CancellationToken cancellationToken)
    {
        if (!await db.LoaiSanPhams.AnyAsync(x => x.MaLoai == model.ProductTypeId, cancellationToken))
            ModelState.AddModelError(nameof(model.ProductTypeId), "Loại sản phẩm không hợp lệ.");
    }

    private async Task ValidateWarningTarget(WarningTargetFormViewModel model, CancellationToken cancellationToken, long? exceptId = null)
    {
        var code = model.Code.Trim().ToUpperInvariant();
        if (await db.DoiTuongCanhBaos.AnyAsync(x => x.MaCode == code && x.MaDoiTuong != exceptId, cancellationToken))
            ModelState.AddModelError(nameof(model.Code), "Mã đối tượng này đã tồn tại.");
        if (model.Type is not ("HEALTH" or "SKIN" or "OTHER"))
            ModelState.AddModelError(nameof(model.Type), "Loại đối tượng không hợp lệ.");
    }
}
