using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Zytonaa.Api.Data;
using Zytonaa.Api.DTOs;
using Zytonaa.Api.Entities;
using Zytonaa.Api.Security;
using Zytonaa.Api.Services;

namespace Zytonaa.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(IAuthService authService, ITokenService tokens, IPasswordHasher<AdminUser> hasher, ZytonaaDbContext db, IWebHostEnvironment environment, IConfiguration configuration, SymmetricSecurityKey signingKey) : ControllerBase
{
    private const string RefreshCookie = "zytonaa_refresh";

    [HttpPost("login")]
    [EnableRateLimiting("password-login")]
    public async Task<IActionResult> Login(PasswordLoginRequest request, CancellationToken cancellationToken)
    {
        var username = (request.Username ?? "").Trim().ToLowerInvariant();
        var user = await db.AdminUsers.FirstOrDefaultAsync(x => x.Username == username, cancellationToken);
        if (user is null || !user.IsActive || !AdminAccess.IsAllowedEmail(configuration, user.Email) || user.PasswordHash is null || string.IsNullOrEmpty(request.Password) || request.Password.Length > 128 || hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Invalid username or password." });
        if (user.MustChangePassword)
            return Ok(new { requiresPasswordChange = true, accessToken = CreateChangeToken(user) });
        return await CreateSession(user, cancellationToken);
    }

    [Authorize]
    [HttpPost("change-initial-password")]
    public async Task<IActionResult> ChangeInitialPassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (User.FindFirstValue("scope") != "change_password" || !Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Forbid();
        var user = await db.AdminUsers.FirstOrDefaultAsync(x => x.Id == id && x.IsActive && x.MustChangePassword, cancellationToken);
        if (user?.PasswordHash is null || string.IsNullOrEmpty(request.CurrentPassword) || hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 12 || request.NewPassword.Length > 128 || request.NewPassword == request.CurrentPassword)
            return BadRequest(new { message = "The new password must be different and contain 12 to 128 characters." });
        user.PasswordHash = hasher.HashPassword(user, request.NewPassword);
        user.MustChangePassword = false;
        foreach (var old in await db.RefreshTokens.Where(x => x.AdminUserId == id && x.RevokedAtUtc == null).ToListAsync(cancellationToken)) old.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return await CreateSession(user, cancellationToken);
    }

    [HttpPost("refresh-token")]
    public async Task<IActionResult> Refresh(CancellationToken cancellationToken)
    {
        if (!HasCsrfHeader() || !Request.Cookies.TryGetValue(RefreshCookie, out var token)) return Unauthorized();
        var response = await authService.RefreshAsync(token, HttpContext.Connection.RemoteIpAddress?.ToString(), cancellationToken);
        SetRefreshCookie(response.RefreshToken);
        return Ok(new { response.AccessToken, response.ExpiresInSeconds, response.User, requiresPasswordChange = false });
    }

    [Authorize(Policy = AuthPolicies.AdminOnly)]
    [HttpGet("me")]
    public async Task<ActionResult<AuthUserDto>> Me(CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Unauthorized();
        var user = await db.AdminUsers.FindAsync([id], cancellationToken);
        return user is null ? Unauthorized() : Ok(new AuthUserDto(user.Id, user.Email, user.DisplayName, user.RoleName, AdminPermissions.All));
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        if (!HasCsrfHeader()) return BadRequest();
        if (Request.Cookies.TryGetValue(RefreshCookie, out var token)) await authService.LogoutAsync(token, cancellationToken);
        Response.Cookies.Delete(RefreshCookie, CookieOptions());
        return NoContent();
    }

    private async Task<IActionResult> CreateSession(AdminUser user, CancellationToken cancellationToken)
    {
        var token = tokens.CreateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken { AdminUserId = user.Id, TokenHash = tokens.HashToken(token), ExpiresAtUtc = DateTime.UtcNow.AddDays(configuration.GetValue("Jwt:RefreshTokenDays", 14)), CreatedByIp = HttpContext.Connection.RemoteIpAddress?.ToString() });
        user.LastLoginAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var response = tokens.CreateAuthResponse(user, token);
        SetRefreshCookie(token);
        return Ok(new { response.AccessToken, response.ExpiresInSeconds, response.User, requiresPasswordChange = false });
    }

    private string CreateChangeToken(AdminUser user)
    {
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Email, user.Email), new Claim("scope", "change_password"), new Claim("auth_method", "password") };
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(configuration["Jwt:Issuer"], configuration["Jwt:Audience"], claims, expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256)));
    }
    private bool HasCsrfHeader() => Request.Headers["X-Zytonaa-Request"] == "1";
    private CookieOptions CookieOptions() => new() { HttpOnly = true, Secure = !environment.IsDevelopment(), SameSite = SameSiteMode.Strict, Path = "/api/auth", MaxAge = TimeSpan.FromDays(configuration.GetValue("Jwt:RefreshTokenDays", 14)) };
    private void SetRefreshCookie(string token) => Response.Cookies.Append(RefreshCookie, token, CookieOptions());
}
