using Microsoft.AspNetCore.Mvc;

namespace webTraCuuSanPhamAnToan.Controllers.Api;

[ApiController]
[Route("api/v1/health")]
public sealed class HealthController : ControllerBase
{
    [HttpGet("live")]
    public IActionResult Live()
    {
        return Ok(new
        {
            status = "Healthy",
            service = "Ingredient Checker API"
        });
    }
}
