using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Zytonaa.Api.Data;
using Zytonaa.Api.DTOs;
using Zytonaa.Api.Entities;
using Zytonaa.Api.Security;

namespace Zytonaa.Api.Services;

public interface IEmailSender
{
    Task<bool> SendOtpAsync(string email, string code, CancellationToken cancellationToken);
}

public sealed class SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task<bool> SendOtpAsync(string email, string code, CancellationToken cancellationToken)
    {
        var host = configuration["Email:SmtpHost"];
        var from = configuration["Email:FromEmail"] ?? "no-reply@zytonaa.com";
        var fromName = configuration["Email:FromName"] ?? "Zytonaa";

        if (string.IsNullOrWhiteSpace(host) || host.Contains("example.com", StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("SMTP is not configured.");
            await Task.CompletedTask;
            return false;
        }

        var username = configuration["Email:SmtpUsername"];
        var password = configuration["Email:SmtpPassword"];
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("SMTP credentials are not configured.");
            throw new InvalidOperationException("SMTP credentials are not configured. Add Email:SmtpUsername and Email:SmtpPassword.");
        }

        using var message = new MailMessage
        {
            From = new MailAddress(from, fromName),
            Subject = "Zytonaa password recovery code",
            Body = $"Your Zytonaa password recovery code is {code}. It expires in 5 minutes. If you did not request it, ignore this message.",
            IsBodyHtml = false
        };
        message.To.Add(email);

        using var client = new SmtpClient(host, configuration.GetValue("Email:SmtpPort", 587))
        {
            EnableSsl = configuration.GetValue("Email:UseSsl", true)
        };

        client.Credentials = new NetworkCredential(username, password);

        try
        {
            await client.SendMailAsync(message, cancellationToken);
            return true;
        }
        catch (SmtpException ex)
        {
            logger.LogError("SMTP delivery failed ({ExceptionType}).", ex.GetType().Name);
            throw new InvalidOperationException("Email delivery failed. Check SMTP settings.");
        }
    }
}

public interface ITokenService
{
    AuthResponse CreateAuthResponse(AdminUser user, string refreshToken);
    string CreateRefreshToken();
    string HashToken(string value);
}

public sealed class TokenService(IConfiguration configuration, SymmetricSecurityKey signingKey) : ITokenService
{
    public AuthResponse CreateAuthResponse(AdminUser user, string refreshToken)
    {
        var expiresMinutes = configuration.GetValue("Jwt:AccessTokenMinutes", 15);
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.DisplayName),
            new Claim(ClaimTypes.Role, user.RoleName),
            new Claim("auth_method", "password"),
            new Claim("session", HashToken(refreshToken))
        };
        claims.AddRange(AdminPermissions.All.Select(permission => new Claim("permission", permission)));

        var token = new JwtSecurityToken(
            issuer: configuration["Jwt:Issuer"] ?? "Zytonaa",
            audience: configuration["Jwt:Audience"] ?? "Zytonaa.Admin",
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(expiresMinutes),
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);
        var authUser = new AuthUserDto(user.Id, user.Email, user.DisplayName, user.RoleName, AdminPermissions.All);
        return new AuthResponse(accessToken, refreshToken, expiresMinutes * 60, authUser);
    }

    public string CreateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }

    public string HashToken(string value)
    {
        using var sha = SHA256.Create();
        return Convert.ToHexString(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));
    }

}

public interface IAuthService
{
    Task<RequestOtpResponse> RequestOtpAsync(string email, string? ipAddress, string? userAgent, CancellationToken cancellationToken);
    Task<AuthResponse> VerifyOtpAsync(string email, string code, string? ipAddress, CancellationToken cancellationToken);
    Task<AuthResponse> RefreshAsync(string refreshToken, string? ipAddress, CancellationToken cancellationToken);
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);
}

public sealed class AuthService(ZytonaaDbContext db, IEmailSender emailSender, ITokenService tokenService, IConfiguration configuration, SymmetricSecurityKey signingKey) : IAuthService
{
    public async Task<RequestOtpResponse> RequestOtpAsync(string email, string? ipAddress, string? userAgent, CancellationToken cancellationToken)
    {
        email = NormalizeEmail(email);
        if (!AdminAccess.IsAllowedEmail(configuration, email))
        {
            throw new UnauthorizedAccessException("This email is not allowed to access the admin dashboard.");
        }

        var admin = await db.AdminUsers.FirstOrDefaultAsync(x => x.Email == email, cancellationToken);
        if (admin is null)
        {
            admin = new AdminUser
            {
                Email = email,
                DisplayName = configuration["Admin:InitialDisplayName"] ?? "Zytonaa Admin",
                RoleName = "Admin",
                IsActive = true
            };
            db.AdminUsers.Add(admin);
        }
        else if (!admin.IsActive)
        {
            throw new UnauthorizedAccessException("This admin account is disabled.");
        }

        var windowStart = DateTime.UtcNow.AddMinutes(-10);
        var attempts = await db.OtpCodes.CountAsync(x => x.Email == email && x.CreatedAtUtc >= windowStart && x.IpAddress == ipAddress, cancellationToken);
        if (attempts >= 3)
        {
            throw new InvalidOperationException("Too many OTP requests. Try again later.");
        }

        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var emailSent = await emailSender.SendOtpAsync(email, code, cancellationToken);
        if (!emailSent)
        {
            throw new InvalidOperationException("Email delivery is not configured. Configure SMTP before requesting OTP.");
        }

        db.OtpCodes.Add(new OtpCode
        {
            Email = email,
            CodeHash = HashOtp(email, code),
            ExpiresAtUtc = DateTime.UtcNow.AddMinutes(5),
            IpAddress = ipAddress,
            UserAgent = userAgent
        });

        await db.SaveChangesAsync(cancellationToken);
        return new RequestOtpResponse(true, 300);
    }

    public async Task<AuthResponse> VerifyOtpAsync(string email, string code, string? ipAddress, CancellationToken cancellationToken)
    {
        email = NormalizeEmail(email);
        if (!AdminAccess.IsAllowedEmail(configuration, email))
        {
            throw new UnauthorizedAccessException("This email is not allowed to access the admin dashboard.");
        }

        var now = DateTime.UtcNow;
        var otp = await db.OtpCodes
            .Where(x => x.Email == email && x.Purpose == "AdminLogin" && x.ConsumedAtUtc == null && x.ExpiresAtUtc > now)
            .OrderByDescending(x => x.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);

        if (otp is null || otp.Attempts >= otp.MaxAttempts)
        {
            throw new UnauthorizedAccessException("Invalid or expired OTP.");
        }

        otp.Attempts++;
        if (!FixedEquals(otp.CodeHash, HashOtp(email, code)))
        {
            await db.SaveChangesAsync(cancellationToken);
            throw new UnauthorizedAccessException("Invalid or expired OTP.");
        }

        var admin = await db.AdminUsers.FirstOrDefaultAsync(x => x.Email == email && x.IsActive, cancellationToken);
        if (admin is null)
        {
            throw new UnauthorizedAccessException("This admin account is not active.");
        }
        otp.ConsumedAtUtc = now;
        admin.LastLoginAtUtc = now;

        var refreshToken = tokenService.CreateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            AdminUserId = admin.Id,
            TokenHash = tokenService.HashToken(refreshToken),
            ExpiresAtUtc = now.AddDays(configuration.GetValue("Jwt:RefreshTokenDays", 14)),
            CreatedByIp = ipAddress
        });

        await db.SaveChangesAsync(cancellationToken);
        return tokenService.CreateAuthResponse(admin, refreshToken);
    }

    public async Task<AuthResponse> RefreshAsync(string refreshToken, string? ipAddress, CancellationToken cancellationToken)
    {
        var hash = tokenService.HashToken(refreshToken);
        var owner = await db.RefreshTokens.AsNoTracking().Where(x => x.TokenHash == hash).Select(x => (Guid?)x.AdminUserId).FirstOrDefaultAsync(cancellationToken);
        if (owner is null) throw new UnauthorizedAccessException("Invalid refresh token.");
        await using var transaction = await AccountSessionLock.AcquireAsync(db, owner.Value, cancellationToken);
        var stored = await db.RefreshTokens.Include(x => x.AdminUser)
            .FirstOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);

        if (stored is null ||
            stored.AdminUser is null ||
            stored.RevokedAtUtc is not null ||
            stored.ExpiresAtUtc <= DateTime.UtcNow ||
            !stored.AdminUser.IsActive ||
            stored.AdminUser.PasswordHash is null ||
            stored.AdminUser.RoleName != "Admin" ||
            stored.AdminUser.MustChangePassword ||
            !AdminAccess.IsAllowedEmail(configuration, stored.AdminUser.Email))
        {
            throw new UnauthorizedAccessException("Invalid refresh token.");
        }

        // Consume once in SQL, including when requests race across API instances.
        var consumed = await db.RefreshTokens
            .Where(x => x.Id == stored.Id && x.RevokedAtUtc == null && x.ExpiresAtUtc > DateTime.UtcNow)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.RevokedAtUtc, DateTime.UtcNow), cancellationToken);
        if (consumed != 1) throw new UnauthorizedAccessException("Invalid refresh token.");
        var newToken = tokenService.CreateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            AdminUserId = stored.AdminUserId,
            TokenHash = tokenService.HashToken(newToken),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(configuration.GetValue("Jwt:RefreshTokenDays", 14)),
            CreatedByIp = ipAddress
        });

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return tokenService.CreateAuthResponse(stored.AdminUser, newToken);
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        var hash = tokenService.HashToken(refreshToken);
        var owner = await db.RefreshTokens.AsNoTracking().Where(x => x.TokenHash == hash).Select(x => (Guid?)x.AdminUserId).FirstOrDefaultAsync(cancellationToken);
        if (owner is not null)
        {
            await using var transaction = await AccountSessionLock.AcquireAsync(db, owner.Value, cancellationToken);
            // Logout invalidates the account's browser sessions, including a rotation
            // that completed just before this request acquired the account lock.
            await db.RefreshTokens.Where(x => x.AdminUserId == owner.Value && x.RevokedAtUtc == null)
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.RevokedAtUtc, DateTime.UtcNow), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
    }

    private string HashOtp(string email, string code)
    {
        using var hmac = new HMACSHA256(signingKey.Key);
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{NormalizeEmail(email)}:{code}")));
    }

    private static string NormalizeEmail(string email) => AdminAccess.NormalizeEmail(email);

    private static bool FixedEquals(string a, string b)
    {
        var left = Encoding.UTF8.GetBytes(a);
        var right = Encoding.UTF8.GetBytes(b);
        return left.Length == right.Length && CryptographicOperations.FixedTimeEquals(left, right);
    }
}






