using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Data;
using webTraCuuSanPhamAnToan.Models.ViewModels;
using webTraCuuSanPhamAnToan.Services;

namespace webTraCuuSanPhamAnToan.Controllers;

[Authorize(Roles = "ADMIN")]
[Route("admin/test-analysis")]
public sealed class AnalysisController(AppDbContext db, AnalysisService analysisService) : WebBaseController
{
    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) => View(await Prepare(new AnalysisTestViewModel(), cancellationToken));

    [HttpPost("")]
    public async Task<IActionResult> Index(AnalysisTestViewModel model, CancellationToken cancellationToken)
    {
        if (!await db.LoaiSanPhams.AnyAsync(x => x.MaLoai == model.ProductTypeId, cancellationToken))
            ModelState.AddModelError(nameof(model.ProductTypeId), "Chọn loại sản phẩm hợp lệ.");
        if (string.IsNullOrWhiteSpace(model.IngredientText))
            ModelState.AddModelError(nameof(model.IngredientText), "Nhập nội dung bảng thành phần.");
        if (!ModelState.IsValid) return View(await Prepare(model, cancellationToken));
        model.Result = await analysisService.AnalyzeAsync(model.IngredientText, model.ProductTypeId, cancellationToken);
        return View(await Prepare(model, cancellationToken));
    }

    private async Task<AnalysisTestViewModel> Prepare(AnalysisTestViewModel model, CancellationToken cancellationToken)
    {
        model.ProductTypes = await db.LoaiSanPhams.AsNoTracking().OrderBy(x => x.TenLoai)
            .Select(x => new SelectListItem(x.TenLoai, x.MaLoai.ToString())).ToListAsync(cancellationToken);
        return model;
    }
}
