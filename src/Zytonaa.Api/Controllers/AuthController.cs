using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zytonaa.Api.Data;
using Zytonaa.Api.DTOs;
using Zytonaa.Api.Security;
using Zytonaa.Api.Services;

namespace Zytonaa.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService, ZytonaaDbContext db) : ControllerBase
{
    [HttpPost("request-otp")]
    public async Task<ActionResult<RequestOtpResponse>> RequestOtp(RequestOtpRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest("Email is required.");
        }

        var response = await authService.RequestOtpAsync(request.Email, HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString(), cancellationToken);
        return Ok(response);
    }

    [HttpPost("verify-otp")]
    public async Task<ActionResult<AuthResponse>> VerifyOtp(VerifyOtpRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.VerifyOtpAsync(request.Email, request.Code, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        return Ok(response);
    }

    [HttpPost("refresh-token")]
    public async Task<ActionResult<AuthResponse>> Refresh(RefreshTokenRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.RefreshAsync(request.RefreshToken, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        return Ok(response);
    }

    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [HttpGet("me")]
    public async Task<ActionResult<AuthUserDto>> Me(CancellationToken cancellationToken)
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(id, out var userId))
        {
            return Unauthorized();
        }

        var user = await db.AdminUsers.FindAsync([userId], cancellationToken);
        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(new AuthUserDto(user.Id, user.Email, user.DisplayName, user.RoleName, AdminPermissions.All));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(LogoutRequest request, CancellationToken cancellationToken)
    {
        await authService.LogoutAsync(request.RefreshToken, cancellationToken);
        return NoContent();
    }

    [HttpPost("Auth/Login")]
    [ApiExplorerSettings(IgnoreApi = true)]
    public IActionResult LegacyPasswordLogin() => BadRequest(new { message = "Password login is disabled. Use /api/auth/request-otp and /api/auth/verify-otp." });
}

[ApiController]
[Route("api/Auth")]
public sealed class LegacyAuthController : ControllerBase
{
    [HttpPost("Login")]
    public IActionResult Login() => BadRequest(new { message = "Password login is disabled. Use /api/auth/request-otp and /api/auth/verify-otp." });
}
