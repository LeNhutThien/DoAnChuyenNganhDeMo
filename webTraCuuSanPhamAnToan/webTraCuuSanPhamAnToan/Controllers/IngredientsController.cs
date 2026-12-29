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
[Route("admin/ingredients")]
public sealed class IngredientsController(AppDbContext db) : WebBaseController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(string? search, CancellationToken cancellationToken)
    {
        var query = db.ThanhPhans.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var value = IngredientNormalizer.Normalize(search);
            query = query.Where(x => x.TenThanhPhan.Contains(search) || x.TenChuanHoa!.Contains(value));
        }
        ViewBag.Search = search;
        return View(await query.OrderBy(x => x.TenThanhPhan).ToListAsync(cancellationToken));
    }

    [HttpGet("create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) => View("Form", await Prepare(new IngredientViewModel(), cancellationToken));

    [HttpPost("create")]
    public async Task<IActionResult> Create(IngredientViewModel model, CancellationToken cancellationToken)
    {
        await ValidateAllergies(model, cancellationToken);
        if (!ModelState.IsValid) return View("Form", await Prepare(model, cancellationToken));
        var ingredient = new ThanhPhan
        {
            TenThanhPhan = model.Name.Trim(),
            TenChuanHoa = IngredientNormalizer.Normalize(model.Name),
            TenKhoaHoc = model.ScientificName,
            MoTa = model.Description,
            CongDung = model.Benefits,
            NhomThanhPhan = model.Group,
            LoaiSanPhamApDung = model.ApplicableProductTypes
        };
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.ThanhPhans.Add(ingredient);
        await db.SaveChangesAsync(cancellationToken);
        await SaveRelatedData(ingredient.MaThanhPhan, model, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["Success"] = "Đã thêm thành phần.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("{id:long}/edit")]
    public async Task<IActionResult> Edit(long id, CancellationToken cancellationToken)
    {
        var item = await db.ThanhPhans.AsNoTracking().Include(x => x.TenGoiKhacs).SingleOrDefaultAsync(x => x.MaThanhPhan == id, cancellationToken);
        if (item is null) return NotFound();
        var model = new IngredientViewModel
        {
            Id = id,
            Name = item.TenThanhPhan,
            ScientificName = item.TenKhoaHoc,
            Description = item.MoTa,
            Benefits = item.CongDung,
            Group = item.NhomThanhPhan,
            ApplicableProductTypes = item.LoaiSanPhamApDung,
            Aliases = string.Join(Environment.NewLine, item.TenGoiKhacs.Select(x => x.TenGoi)),
            SelectedAllergies = await db.DiUngThanhPhans.Where(x => x.MaThanhPhan == id).Select(x => x.MaDiUng).ToListAsync(cancellationToken)
        };
        return View("Form", await Prepare(model, cancellationToken));
    }

    [HttpPost("{id:long}/edit")]
    public async Task<IActionResult> Edit(long id, IngredientViewModel model, CancellationToken cancellationToken)
    {
        var item = await db.ThanhPhans.FindAsync([id], cancellationToken);
        if (item is null) return NotFound();
        await ValidateAllergies(model, cancellationToken);
        if (!ModelState.IsValid) return View("Form", await Prepare(model, cancellationToken));
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        item.TenThanhPhan = model.Name.Trim();
        item.TenChuanHoa = IngredientNormalizer.Normalize(model.Name);
        item.TenKhoaHoc = model.ScientificName;
        item.MoTa = model.Description;
        item.CongDung = model.Benefits;
        item.NhomThanhPhan = model.Group;
        item.LoaiSanPhamApDung = model.ApplicableProductTypes;
        await SaveRelatedData(id, model, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["Success"] = "Đã cập nhật thành phần và tên gọi khác.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:long}/deactivate")]
    public async Task<IActionResult> Deactivate(long id, CancellationToken cancellationToken)
    {
        var item = await db.ThanhPhans.FindAsync([id], cancellationToken);
        if (item is null) return NotFound();
        item.TrangThai = "NGUNG_HOAT_DONG";
        await db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã ngừng hoạt động thành phần.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<IngredientViewModel> Prepare(IngredientViewModel model, CancellationToken cancellationToken)
    {
        model.AllergyOptions = await db.DiUngs.AsNoTracking().OrderBy(x => x.TenDiUng)
            .Select(x => new SelectListItem(x.TenDiUng, x.MaDiUng.ToString(), model.SelectedAllergies.Contains(x.MaDiUng)))
            .ToListAsync(cancellationToken);
        return model;
    }

    private async Task SaveRelatedData(long ingredientId, IngredientViewModel model, CancellationToken cancellationToken)
    {
        var aliases = await db.TenGoiKhacs.Where(x => x.MaThanhPhan == ingredientId).ToListAsync(cancellationToken);
        var desiredAliases = (model.Aliases ?? "").Split(new[] { '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .GroupBy(IngredientNormalizer.Normalize).Select(group => group.First()).ToList();
        var desiredNormalizedAliases = desiredAliases.Select(IngredientNormalizer.Normalize).ToHashSet(StringComparer.Ordinal);
        db.TenGoiKhacs.RemoveRange(aliases.Where(x => !desiredNormalizedAliases.Contains(x.TenChuanHoa)));
        foreach (var alias in desiredAliases)
        {
            var normalized = IngredientNormalizer.Normalize(alias);
            var existing = aliases.FirstOrDefault(x => x.TenChuanHoa == normalized);
            if (existing is null)
                db.TenGoiKhacs.Add(new TenGoiKhac { MaThanhPhan = ingredientId, TenGoi = alias, TenChuanHoa = normalized });
            else
                existing.TenGoi = alias;
        }

        var allergyLinks = await db.DiUngThanhPhans.Where(x => x.MaThanhPhan == ingredientId).ToListAsync(cancellationToken);
        var selectedAllergies = model.SelectedAllergies.Distinct().ToArray();
        db.DiUngThanhPhans.RemoveRange(allergyLinks.Where(x => !selectedAllergies.Contains(x.MaDiUng)));
        foreach (var allergyId in selectedAllergies.Where(x => allergyLinks.All(link => link.MaDiUng != x)))
            db.DiUngThanhPhans.Add(new DiUngThanhPhan { MaThanhPhan = ingredientId, MaDiUng = allergyId });
    }

    private async Task ValidateAllergies(IngredientViewModel model, CancellationToken cancellationToken)
    {
        var selectedIds = model.SelectedAllergies.Distinct().ToArray();
        if (selectedIds.Length != 0 && await db.DiUngs.CountAsync(x => selectedIds.Contains(x.MaDiUng), cancellationToken) != selectedIds.Length)
            ModelState.AddModelError(nameof(model.SelectedAllergies), "Danh sách dị ứng có mục không hợp lệ.");
    }
}
