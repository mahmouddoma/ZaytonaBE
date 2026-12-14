using Microsoft.EntityFrameworkCore;
using Zytonaa.Api.Data;

namespace Zytonaa.Api.Security;

public static class AdminSessionValidation
{
    // One fresh SQL statement per validation. Never cache account or revocation state.
    public static async Task<bool> IsCurrentAsync(ZytonaaDbContext db, Guid userId, string email, string? session, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(session)) return false;
        var account = await db.AdminUsers.AsNoTracking().Where(user => user.Id == userId)
            .Select(user => new
            {
                user.IsActive, user.RoleName, user.Email, user.MustChangePassword,
                HasPassword = user.PasswordHash != null,
                HasSession = db.RefreshTokens.Any(token => token.AdminUserId == user.Id && token.TokenHash == session &&
                    token.RevokedAtUtc == null && token.ExpiresAtUtc > DateTime.UtcNow)
            }).SingleOrDefaultAsync(cancellationToken);
        // Keep the original ordinal .NET checks; SQL collation may ignore case/trailing spaces.
        return account is not null && account.IsActive && account.RoleName == "Admin" && account.Email == email &&
            account.HasPassword && !account.MustChangePassword && account.HasSession;
    }
}
