using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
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
public sealed class AuthController(IAuthService authService, ITokenService tokens, IPasswordHasher<AdminUser> hasher, ZytonaaDbContext db, IWebHostEnvironment environment, IConfiguration configuration, SymmetricSecurityKey signingKey, IEmailSender emailSender) : ControllerBase
{
    private const string RefreshCookie = "zytonaa_refresh";
    private const string RecoveryPurpose = "PrimaryPasswordRecovery";

    [HttpPost("request-password-recovery")]
    [EnableRateLimiting("otp-verification")]
    public async Task<IActionResult> RequestPasswordRecovery(RequestOtpRequest request, CancellationToken cancellationToken)
    {
        var email = AdminAccess.NormalizeEmail(request.Email ?? "");
        var primary = string.IsNullOrWhiteSpace(configuration["Admin:InitialEmail"]) ? "" : AdminAccess.NormalizeEmail(configuration["Admin:InitialEmail"]!);
        if (string.IsNullOrEmpty(primary) || email != primary) return Ok();
        var id = await db.AdminUsers.AsNoTracking().Where(x => x.Email == primary && x.IsActive && x.RoleName == "Admin").Select(x => (Guid?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (id is null || !AdminAccess.IsAllowedEmail(configuration, primary)) return Ok();
        await using var transaction = await AccountSessionLock.AcquireAsync(db, id.Value, cancellationToken);
        var now = DateTime.UtcNow;
        if (await db.OtpCodes.CountAsync(x => x.Email == primary && x.Purpose == RecoveryPurpose && x.CreatedAtUtc >= now.AddMinutes(-10), cancellationToken) >= 3) return Ok();
        var existing = await db.OtpCodes.Where(x => x.Email == primary && x.Purpose == RecoveryPurpose && x.ConsumedAtUtc == null).ToListAsync(cancellationToken);
        foreach (var otp in existing) otp.ConsumedAtUtc = now;
        var code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6");
        db.OtpCodes.Add(new OtpCode { Email = primary, Purpose = RecoveryPurpose, CodeHash = RecoveryHash(primary, code), CreatedAtUtc = now, ExpiresAtUtc = now.AddMinutes(5), IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString() });
        await db.SaveChangesAsync(cancellationToken);
        try
        {
            if (!await emailSender.SendOtpAsync(primary, code, cancellationToken)) return Ok();
        }
        catch (InvalidOperationException) { return Ok(); }
        await transaction.CommitAsync(cancellationToken);
        return Ok();
    }

    [HttpPost("recover-password")]
    [EnableRateLimiting("otp-verification")]
    public async Task<IActionResult> RecoverPassword(RecoverPasswordRequest request, CancellationToken cancellationToken)
    {
        var email = AdminAccess.NormalizeEmail(request.Email ?? "");
        var primary = string.IsNullOrWhiteSpace(configuration["Admin:InitialEmail"]) ? "" : AdminAccess.NormalizeEmail(configuration["Admin:InitialEmail"]!);
        if (string.IsNullOrEmpty(primary) || email != primary || !AdminAccess.IsAllowedEmail(configuration, primary)) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 12 || request.NewPassword.Length > 128) return BadRequest();
        var id = await db.AdminUsers.AsNoTracking().Where(x => x.Email == primary && x.IsActive && x.RoleName == "Admin").Select(x => (Guid?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (id is null) return Unauthorized();
        await using var transaction = await AccountSessionLock.AcquireAsync(db, id.Value, cancellationToken);
        var user = await db.AdminUsers.FirstOrDefaultAsync(x => x.Id == id && x.Email == primary && x.IsActive && x.RoleName == "Admin", cancellationToken);
        var now = DateTime.UtcNow;
        var otp = await db.OtpCodes.Where(x => x.Email == primary && x.Purpose == RecoveryPurpose && x.ConsumedAtUtc == null && x.ExpiresAtUtc > now).OrderByDescending(x => x.CreatedAtUtc).FirstOrDefaultAsync(cancellationToken);
        if (user is null || otp is null || otp.Attempts >= otp.MaxAttempts) return Unauthorized();
        otp.Attempts++;
        var supplied = RecoveryHash(primary, request.Code ?? "");
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(otp.CodeHash), Encoding.UTF8.GetBytes(supplied)))
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Unauthorized();
        }
        otp.ConsumedAtUtc = now;
        user.PasswordHash = hasher.HashPassword(user, request.NewPassword);
        user.MustChangePassword = false;
        foreach (var session in await db.RefreshTokens.Where(x => x.AdminUserId == id && x.RevokedAtUtc == null).ToListAsync(cancellationToken)) session.RevokedAtUtc = now;
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    private string RecoveryHash(string email, string code)
    {
        using var hmac = new HMACSHA256(signingKey.Key);
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{RecoveryPurpose}:{email}:{code}")));
    }

    [HttpPost("login")]
    [EnableRateLimiting("password-login")]
    public async Task<IActionResult> Login(PasswordLoginRequest request, CancellationToken cancellationToken)
    {
        var username = (request.Username ?? "").Trim().ToLowerInvariant();
        var owner = await db.AdminUsers.AsNoTracking().Where(x => x.Username == username).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(cancellationToken);
        if (owner is null) return Unauthorized(new { message = "Invalid username or password." });
        await using var transaction = await AccountSessionLock.AcquireAsync(db, owner.Value, cancellationToken);
        var user = await db.AdminUsers.FirstOrDefaultAsync(x => x.Username == username, cancellationToken);
        var verification = user is not null && user.PasswordHash is not null && request.Password is { Length: > 0 and <= 128 }
            ? hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) : PasswordVerificationResult.Failed;
        if (user is null || !user.IsActive || user.RoleName != "Admin" || !AdminAccess.IsAllowedEmail(configuration, user.Email) || verification == PasswordVerificationResult.Failed)
            return Unauthorized(new { message = "Invalid username or password." });
        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = hasher.HashPassword(user, request.Password);
            await db.SaveChangesAsync(cancellationToken);
        }
        if (user.MustChangePassword)
        {
            var setup = Ok(new { requiresPasswordChange = true, accessToken = CreateChangeToken(user) });
            await transaction.CommitAsync(cancellationToken);
            return setup;
        }
        var result = await CreateSession(user, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    [Authorize]
    [HttpPost("change-initial-password")]
    public async Task<IActionResult> ChangeInitialPassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (User.FindFirstValue("scope") != "change_password" || !Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Forbid();
        await using var transaction = await AccountSessionLock.AcquireAsync(db, id, cancellationToken);
        var user = await db.AdminUsers.FirstOrDefaultAsync(x => x.Id == id && x.IsActive && x.MustChangePassword, cancellationToken);
        if (user?.PasswordHash is null || User.FindFirstValue("password_version") != tokens.HashToken(user.PasswordHash) || string.IsNullOrEmpty(request.CurrentPassword) || request.CurrentPassword.Length > 128 || hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 12 || request.NewPassword.Length > 128 || request.NewPassword == request.CurrentPassword)
            return BadRequest(new { message = "The new password must be different and contain 12 to 128 characters." });
        user.PasswordHash = hasher.HashPassword(user, request.NewPassword);
        user.MustChangePassword = false;
        foreach (var otp in await db.OtpCodes.Where(x => x.Email == user.Email && x.Purpose == RecoveryPurpose && x.ConsumedAtUtc == null).ToListAsync(cancellationToken)) otp.ConsumedAtUtc = DateTime.UtcNow;
        foreach (var old in await db.RefreshTokens.Where(x => x.AdminUserId == id && x.RevokedAtUtc == null).ToListAsync(cancellationToken)) old.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var result = await CreateSession(user, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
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
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)) return Unauthorized();
        await using var transaction = await AccountSessionLock.AcquireAsync(db, id, cancellationToken);
        var session = User.FindFirstValue("session");
        if (!await db.RefreshTokens.AnyAsync(x => x.AdminUserId == id && x.TokenHash == session && x.RevokedAtUtc == null && x.ExpiresAtUtc > DateTime.UtcNow, cancellationToken)) return Unauthorized();
        var user = await db.AdminUsers.FirstOrDefaultAsync(x => x.Id == id && x.IsActive && !x.MustChangePassword, cancellationToken);
        if (user?.PasswordHash is null || string.IsNullOrEmpty(request.CurrentPassword) || request.CurrentPassword.Length > 128 || hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed) return Unauthorized();
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 12 || request.NewPassword.Length > 128 || request.NewPassword == request.CurrentPassword)
            return BadRequest(new { message = "The new password must be different and contain 12 to 128 characters." });
        user.PasswordHash = hasher.HashPassword(user, request.NewPassword);
        foreach (var otp in await db.OtpCodes.Where(x => x.Email == user.Email && x.Purpose == RecoveryPurpose && x.ConsumedAtUtc == null).ToListAsync(cancellationToken)) otp.ConsumedAtUtc = DateTime.UtcNow;
        foreach (var old in await db.RefreshTokens.Where(x => x.AdminUserId == id && x.RevokedAtUtc == null).ToListAsync(cancellationToken)) old.RevokedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        var result = await CreateSession(user, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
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
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Email, user.Email), new Claim("scope", "change_password"), new Claim("auth_method", "password"), new Claim("password_version", tokens.HashToken(user.PasswordHash!)) };
        return new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(configuration["Jwt:Issuer"], configuration["Jwt:Audience"], claims, expires: DateTime.UtcNow.AddMinutes(5), signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256)));
    }
    private bool HasCsrfHeader() => Request.Headers["X-Zytonaa-Request"] == "1";
    private CookieOptions CookieOptions() => new() { HttpOnly = true, Secure = !environment.IsDevelopment(), SameSite = SameSiteMode.Strict, Path = "/api/auth", MaxAge = TimeSpan.FromDays(configuration.GetValue("Jwt:RefreshTokenDays", 14)) };
    private void SetRefreshCookie(string token) => Response.Cookies.Append(RefreshCookie, token, CookieOptions());
}
