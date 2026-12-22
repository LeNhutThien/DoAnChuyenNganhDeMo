using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace webTraCuuSanPhamAnToan.Controllers;

[Authorize(Roles = "ADMIN,EXPERT")]
public sealed class AdminController : Controller
{
    public IActionResult Index()
    {
        return User.IsInRole("ADMIN")
            ? RedirectToAction("Index", "Dashboard")
            : RedirectToAction("Index", "Products");
    }
}
