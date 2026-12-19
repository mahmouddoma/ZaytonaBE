using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Zytonaa.Api.Data;
using Zytonaa.Api.DTOs;
using Zytonaa.Api.Entities;
using Zytonaa.Api.Security;
using Zytonaa.Api.Services;

namespace Zytonaa.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.ManageUsers)]
[Route("api/admin/users")]
public sealed class AdminUsersController(ZytonaaDbContext db, IConfiguration configuration, IPasswordHasher<AdminUser> hasher) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AdminUserManagementDto>>> Get(CancellationToken cancellationToken)
    {
        var primary = string.IsNullOrWhiteSpace(configuration["Admin:InitialEmail"]) ? "" : AdminAccess.NormalizeEmail(configuration["Admin:InitialEmail"]!);
        var users = await db.AdminUsers
            .AsNoTracking()
            .OrderByDescending(x => x.IsActive)
            .ThenBy(x => x.Email)
            .Select(x => new AdminUserManagementDto(
                x.Id,
                x.Email,
                x.DisplayName,
                x.RoleName,
                x.IsActive,
                x.CreatedAtUtc,
                x.UpdatedAtUtc,
                x.LastLoginAtUtc,
                x.Username,
                x.Version,
                primary != "" && x.Email == primary))
            .ToListAsync(cancellationToken);

        return Ok(users);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<AdminUserManagementDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var user = await db.AdminUsers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (user is null) return NotFound();

        return Ok(ToDto(user));
    }

    [HttpPost]
    public async Task<ActionResult<AdminUserManagementDto>> Create(AdminUserUpsertRequest request, CancellationToken cancellationToken)
    {
        if (!IsPrimaryActor()) return Forbid();
        var email = NormalizeEmail(request.Email);
        EnsureAllowedAdminEmail(email);
        var displayName = Required(request.DisplayName, "DisplayName");
        var username = NormalizeUsername(request.Username);
        if (await db.AdminUsers.AnyAsync(x => x.Username == username, cancellationToken)) return BadRequest("Username already exists.");

        if (string.IsNullOrWhiteSpace(request.TemporaryPassword) || request.TemporaryPassword.Length < 12 || request.TemporaryPassword.Length > 128)
            return BadRequest("Temporary password must contain 12 to 128 characters.");

        var exists = await db.AdminUsers.AnyAsync(x => x.Email == email, cancellationToken);
        if (exists) return BadRequest("This admin email already exists.");

        var user = new AdminUser
        {
            Email = email,
            Username = username,
            DisplayName = displayName,
            RoleName = "Admin",
            IsActive = request.IsActive
        };
        user.PasswordHash = hasher.HashPassword(user, request.TemporaryPassword);
        user.MustChangePassword = true;

        db.AdminUsers.Add(user);
        await db.SaveChangesAsync(cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = user.Id }, ToDto(user));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<AdminUserManagementDto>> Update(Guid id, AdminUserUpsertRequest request, CancellationToken cancellationToken)
    {
        if (!IsPrimaryActor()) return Forbid();
        var expected = Request.Headers["X-Account-Version"].ToString();
        if (string.IsNullOrWhiteSpace(expected)) return StatusCode(428, new { code = "account_version_required" });
        await using var transaction = await AccountSessionLock.AcquireManagementAsync(db, id, cancellationToken);
        var user = await db.AdminUsers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (user is null) return NotFound();
        if (expected != Convert.ToBase64String(user.Version)) return Conflict(new { code = "account_version_conflict" });

        if (IsPrimary(user.Email) && (!request.IsActive || NormalizeEmail(request.Email) != user.Email || !string.IsNullOrEmpty(request.TemporaryPassword)))
            return BadRequest(new { message = "The primary administrator cannot be disabled, reset or have its email changed here." });

        if (user.IsActive && !request.IsActive && await db.AdminUsers.CountAsync(x => x.IsActive, cancellationToken) <= 1)
            return BadRequest("At least one active admin must remain.");

        var email = NormalizeEmail(request.Email);
        EnsureAllowedAdminEmail(email);
        var displayName = Required(request.DisplayName, "DisplayName");
        var username = string.IsNullOrWhiteSpace(request.Username) ? user.Username : NormalizeUsername(request.Username);
        if (await db.AdminUsers.AnyAsync(x => x.Id != id && x.Username == username, cancellationToken)) return BadRequest("Username already exists.");

        var duplicate = await db.AdminUsers.AnyAsync(x => x.Id != id && x.Email == email, cancellationToken);
        if (duplicate) return BadRequest("This admin email already exists.");

        user.Email = email;
        user.Username = username;
        user.DisplayName = displayName;
        user.IsActive = request.IsActive;
        // Deactivation must remain a revocation after the account is re-enabled.
        if (!request.IsActive)
        {
            var sessions = await db.RefreshTokens.Where(x => x.AdminUserId == id && x.RevokedAtUtc == null).ToListAsync(cancellationToken);
            foreach (var session in sessions) session.RevokedAtUtc = DateTime.UtcNow;
        }
        if (!string.IsNullOrEmpty(request.TemporaryPassword))
        {
            if (request.TemporaryPassword.Length < 12 || request.TemporaryPassword.Length > 128) return BadRequest("Temporary password must contain 12 to 128 characters.");
            user.PasswordHash = hasher.HashPassword(user, request.TemporaryPassword);
            user.MustChangePassword = true;
            var sessions = await db.RefreshTokens.Where(x => x.AdminUserId == id && x.RevokedAtUtc == null).ToListAsync(cancellationToken);
            foreach (var session in sessions) session.RevokedAtUtc = DateTime.UtcNow;
        }
        user.UpdatedAtUtc = DateTime.UtcNow;

        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return Conflict(new { code = "account_version_conflict" }); }
        await transaction.CommitAsync(cancellationToken);
        return Ok(ToDto(user));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!IsPrimaryActor()) return Forbid();
        var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (Guid.TryParse(currentUserId, out var currentId) && currentId == id)
        {
            return BadRequest("You cannot delete your own admin account while logged in.");
        }

        var expected = Request.Headers["X-Account-Version"].ToString();
        if (string.IsNullOrWhiteSpace(expected)) return StatusCode(428, new { code = "account_version_required" });
        await using var transaction = await AccountSessionLock.AcquireManagementAsync(db, id, cancellationToken);
        var user = await db.AdminUsers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (user is null) return NotFound();
        if (IsPrimary(user.Email)) return BadRequest(new { message = "The primary administrator cannot be deleted." });
        if (expected != Convert.ToBase64String(user.Version)) return Conflict(new { code = "account_version_conflict" });

        if (user.IsActive && await db.AdminUsers.CountAsync(x => x.IsActive, cancellationToken) <= 1)
        {
            return BadRequest("At least one active admin must remain.");
        }

        db.AdminUsers.Remove(user);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateConcurrencyException) { return Conflict(new { code = "account_version_conflict" }); }
        await transaction.CommitAsync(cancellationToken);
        return NoContent();
    }

    private AdminUserManagementDto ToDto(AdminUser user) => new(
        user.Id,
        user.Email,
        user.DisplayName,
        user.RoleName,
        user.IsActive,
        user.CreatedAtUtc,
        user.UpdatedAtUtc,
        user.LastLoginAtUtc,
        user.Username,
        user.Version,
        IsPrimary(user.Email));

    private bool IsPrimary(string? email) => !string.IsNullOrWhiteSpace(configuration["Admin:InitialEmail"]) &&
        string.Equals(AdminAccess.NormalizeEmail(configuration["Admin:InitialEmail"]!), email, StringComparison.OrdinalIgnoreCase);

    private bool IsPrimaryActor() => IsPrimary(User.FindFirstValue(ClaimTypes.Email));

    private static string NormalizeUsername(string? value)
    {
        var username = Required(value, "Username").ToLowerInvariant();
        if (username.Length > 100 || username.Any(char.IsWhiteSpace)) throw new RequestValidationException("Username must be at most 100 characters and contain no spaces.");
        return username;
    }

    private static string NormalizeEmail(string value)
    {
        return AdminAccess.NormalizeEmail(Required(value, "Email"));
    }

    private void EnsureAllowedAdminEmail(string email)
    {
        if (!AdminAccess.IsAllowedEmail(configuration, email))
        {
            throw new RequestValidationException("Only configured admin emails can be managed.");
        }
    }

    private static string Required(string? value, string fieldName)
    {
        return string.IsNullOrWhiteSpace(value) ? throw new RequestValidationException($"{fieldName} is required.") : value.Trim();
    }
}
