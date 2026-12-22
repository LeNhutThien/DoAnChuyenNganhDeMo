using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.Entities;
using webTraCuuSanPhamAnToan.Models.ViewModels;

namespace webTraCuuSanPhamAnToan.Controllers;

[Authorize(Roles = "ADMIN,EXPERT")]
[Route("admin/warning-rules")]
public sealed class WarningRulesController(AppDbContext db) : WebBaseController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var rules = await db.QuyTacCanhBaos.AsNoTracking().ToListAsync(cancellationToken);
        var ingredients = await db.ThanhPhans.AsNoTracking().ToDictionaryAsync(x => x.MaThanhPhan, x => x.TenThanhPhan, cancellationToken);
        var types = await db.LoaiSanPhams.AsNoTracking().ToDictionaryAsync(x => x.MaLoai, x => x.TenLoai, cancellationToken);
        ViewBag.Ingredients = ingredients;
        ViewBag.Types = types;
        return View(rules);
    }

    [HttpGet("create")]
    public async Task<IActionResult> Create(CancellationToken cancellationToken) => View("Form", await Prepare(new WarningRuleViewModel(), cancellationToken));

    [HttpPost("create")]
    public async Task<IActionResult> Create(WarningRuleViewModel model, CancellationToken cancellationToken)
    {
        await ValidateRule(model, cancellationToken);
        if (!ModelState.IsValid) return View("Form", await Prepare(model, cancellationToken));
        var rule = new QuyTacCanhBao
        {
            MaThanhPhan = model.IngredientId,
            MaLoai = model.ProductTypeId,
            MucCanhBao = model.WarningLevel,
            DieuKienCanhBao = model.Condition,
            NguonThamKhao = model.Source
        };
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.QuyTacCanhBaos.Add(rule);
        await db.SaveChangesAsync(cancellationToken);
        await SaveTargets(rule.MaQuyTac, model.SelectedTargets, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["Success"] = "Đã thêm quy tắc cảnh báo.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet("{id:long}/edit")]
    public async Task<IActionResult> Edit(long id, CancellationToken cancellationToken)
    {
        var rule = await db.QuyTacCanhBaos.FindAsync([id], cancellationToken);
        if (rule is null) return NotFound();
        var model = new WarningRuleViewModel
        {
            Id = id, IngredientId = rule.MaThanhPhan, ProductTypeId = rule.MaLoai,
            WarningLevel = rule.MucCanhBao, Condition = rule.DieuKienCanhBao, Source = rule.NguonThamKhao,
            SelectedTargets = await db.QuyTacDoiTuongs.Where(x => x.MaQuyTac == id).Select(x => x.MaDoiTuong).ToListAsync(cancellationToken)
        };
        return View("Form", await Prepare(model, cancellationToken));
    }

    [HttpPost("{id:long}/edit")]
    public async Task<IActionResult> Edit(long id, WarningRuleViewModel model, CancellationToken cancellationToken)
    {
        var rule = await db.QuyTacCanhBaos.FindAsync([id], cancellationToken);
        if (rule is null) return NotFound();
        await ValidateRule(model, cancellationToken);
        if (!ModelState.IsValid) return View("Form", await Prepare(model, cancellationToken));
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        rule.MaThanhPhan = model.IngredientId;
        rule.MaLoai = model.ProductTypeId;
        rule.MucCanhBao = model.WarningLevel;
        rule.DieuKienCanhBao = model.Condition;
        rule.NguonThamKhao = model.Source;
        await SaveTargets(id, model.SelectedTargets, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        TempData["Success"] = "Đã cập nhật quy tắc cảnh báo.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "ADMIN")]
    [HttpPost("{id:long}/delete")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var rule = await db.QuyTacCanhBaos.FindAsync([id], cancellationToken);
        if (rule is null) return NotFound();
        db.QuyTacDoiTuongs.RemoveRange(await db.QuyTacDoiTuongs.Where(x => x.MaQuyTac == id).ToListAsync(cancellationToken));
        db.QuyTacCanhBaos.Remove(rule);
        await db.SaveChangesAsync(cancellationToken);
        TempData["Success"] = "Đã xóa quy tắc cảnh báo.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<WarningRuleViewModel> Prepare(WarningRuleViewModel model, CancellationToken cancellationToken)
    {
        ViewBag.Ingredients = await db.ThanhPhans.AsNoTracking().OrderBy(x => x.TenThanhPhan).ToListAsync(cancellationToken);
        ViewBag.ProductTypes = await db.LoaiSanPhams.AsNoTracking().ToListAsync(cancellationToken);
        ViewBag.Targets = await db.DoiTuongCanhBaos.AsNoTracking().OrderBy(x => x.TenDoiTuong).ToListAsync(cancellationToken);
        return model;
    }

    private async Task SaveTargets(long ruleId, IEnumerable<long> selectedIds, CancellationToken cancellationToken)
    {
        var desiredIds = selectedIds.Distinct().ToArray();
        var existing = await db.QuyTacDoiTuongs.Where(x => x.MaQuyTac == ruleId).ToListAsync(cancellationToken);
        db.QuyTacDoiTuongs.RemoveRange(existing.Where(x => !desiredIds.Contains(x.MaDoiTuong)));
        foreach (var targetId in desiredIds.Where(id => existing.All(x => x.MaDoiTuong != id)))
            db.QuyTacDoiTuongs.Add(new QuyTacDoiTuong { MaQuyTac = ruleId, MaDoiTuong = targetId });
    }

    private async Task ValidateRule(WarningRuleViewModel model, CancellationToken cancellationToken)
    {
        if (!await db.ThanhPhans.AnyAsync(x => x.MaThanhPhan == model.IngredientId && x.TrangThai == "HOAT_DONG", cancellationToken))
            ModelState.AddModelError(nameof(model.IngredientId), "Chọn một thành phần đang hoạt động.");
        if (model.ProductTypeId.HasValue && !await db.LoaiSanPhams.AnyAsync(x => x.MaLoai == model.ProductTypeId.Value, cancellationToken))
            ModelState.AddModelError(nameof(model.ProductTypeId), "Loại sản phẩm không hợp lệ.");
        if (model.WarningLevel is not ("GREEN" or "YELLOW" or "RED" or "UNKNOWN"))
            ModelState.AddModelError(nameof(model.WarningLevel), "Mức cảnh báo không hợp lệ.");
        var selectedIds = model.SelectedTargets.Distinct().ToArray();
        if (selectedIds.Length != 0 && await db.DoiTuongCanhBaos.CountAsync(x => selectedIds.Contains(x.MaDoiTuong), cancellationToken) != selectedIds.Length)
            ModelState.AddModelError(nameof(model.SelectedTargets), "Đối tượng cảnh báo có mục không hợp lệ.");
    }
}
