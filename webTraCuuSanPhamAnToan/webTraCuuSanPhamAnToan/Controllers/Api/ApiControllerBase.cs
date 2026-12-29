using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using webTraCuuSanPhamAnToan.Models.Api;

namespace webTraCuuSanPhamAnToan.Controllers.Api;

[ApiController]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult OkResponse<T>(T data, string message = "Thành công.") =>
        Ok(ApiResponse<T>.Ok(data, message));

    protected ActionResult CreatedResponse<T>(T data, string message = "Tạo thành công.") =>
        StatusCode(StatusCodes.Status201Created, ApiResponse<T>.Ok(data, message));

    protected ActionResult BadRequestError(string message, string errorCode = "BAD_REQUEST", object? data = null) =>
        BadRequest(ApiResponse<object>.Fail(message, errorCode, data));

    protected ActionResult UnauthorizedError(string message = "Bạn cần đăng nhập hoặc token không hợp lệ.", string errorCode = "UNAUTHORIZED") =>
        StatusCode(StatusCodes.Status401Unauthorized, ApiResponse<object>.Fail(message, errorCode));

    protected ActionResult ForbiddenError(string message = "Bạn không có quyền thực hiện thao tác này.", string errorCode = "FORBIDDEN") =>
        StatusCode(StatusCodes.Status403Forbidden, ApiResponse<object>.Fail(message, errorCode));

    protected ActionResult NotFoundError(string message, string errorCode = "NOT_FOUND") =>
        NotFound(ApiResponse<object>.Fail(message, errorCode));

    protected ActionResult ConflictError(string message, string errorCode = "CONFLICT") =>
        Conflict(ApiResponse<object>.Fail(message, errorCode));

    protected long CurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!long.TryParse(raw, out var id))
            throw new InvalidOperationException("Missing NameIdentifier claim.");
        return id;
    }

    protected async Task<long?> TryGetBearerUserIdAsync()
    {
        var auth = await HttpContext.AuthenticateAsync(JwtBearerDefaults.AuthenticationScheme);
        if (!auth.Succeeded || auth.Principal is null) return null;

        var raw = auth.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return long.TryParse(raw, out var id) ? id : null;
    }
}
