using System.Security.Cryptography;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Zytonaa.Api.Controllers;
using Zytonaa.Api.Data;
using Zytonaa.Api.DTOs;
using Zytonaa.Api.Entities;
using Zytonaa.Api.Services;

namespace Zytonaa.Security.Tests;

public class PasswordRecoveryTests
{
    private sealed class Mail : IEmailSender
    {
        public string? Code;
        public Task<bool> SendOtpAsync(string email, string code, CancellationToken ct) { Code = code; return Task.FromResult(true); }
    }

    [Fact]
    public async Task OnlyPrimaryCanManageAccountsAndPrimaryCannotBeResetOrDisabled()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        await using var db = new ZytonaaDbContext(new DbContextOptionsBuilder<ZytonaaDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Admin:InitialEmail"] = "primary@example.invalid", ["Admin:AllowedEmails:0"] = "other@example.invalid" }).Build();
        var primary = new AdminUser { Email = "primary@example.invalid", Username = "primary", DisplayName = "Primary" };
        db.AdminUsers.Add(primary); await db.SaveChangesAsync();
        var http = new DefaultHttpContext();
        http.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Email, "other@example.invalid")], "test"));
        var controller = new AdminUsersController(db, config, new PasswordHasher<AdminUser>()) { ControllerContext = new ControllerContext { HttpContext = http } };
        var update = new AdminUserUpsertRequest(primary.Email, primary.DisplayName, true, "new-password-123", primary.Username);
        Assert.IsType<ForbidResult>((await controller.Update(primary.Id, update, default)).Result);
        Assert.IsType<ForbidResult>((await controller.Create(update, default)).Result);
        Assert.IsType<ForbidResult>(await controller.Delete(primary.Id, default));
        http.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Email, primary.Email)], "test"));
        http.Request.Headers["X-Account-Version"] = Convert.ToBase64String(primary.Version);
        Assert.IsType<BadRequestObjectResult>((await controller.Update(primary.Id, update, default)).Result);
        Assert.IsType<BadRequestObjectResult>((await controller.Update(primary.Id, update with { TemporaryPassword = null, IsActive = false }, default)).Result);
        Assert.IsType<BadRequestObjectResult>(await controller.Delete(primary.Id, default));
    }

    [Fact]
    public async Task OnlyPrimaryCanRecoverAndCodeIsSingleUseAndRevokesSessions()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:"); await connection.OpenAsync();
        await using var db = new ZytonaaDbContext(new DbContextOptionsBuilder<ZytonaaDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> {
            ["Admin:InitialEmail"] = "primary@example.invalid", ["Admin:AllowedEmails:0"] = "primary@example.invalid", ["Admin:AllowedEmails:1"] = "other@example.invalid"
        }).Build();
        var key = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(64));
        var tokenService = new TokenService(config, key); var mail = new Mail();
        var hasher = new PasswordHasher<AdminUser>();
        var user = new AdminUser { Email = "primary@example.invalid", Username = "primary", DisplayName = "Primary", MustChangePassword = false };
        user.PasswordHash = hasher.HashPassword(user, "old-password-123");
        db.AdminUsers.Add(user);
        db.AdminUsers.Add(new AdminUser { Email = "other@example.invalid", Username = "other", DisplayName = "Other" });
        db.RefreshTokens.Add(new RefreshToken { AdminUserId = user.Id, TokenHash = "old-session", ExpiresAtUtc = DateTime.UtcNow.AddHours(1) });
        await db.SaveChangesAsync();
        var controller = new AuthController(new AuthService(db, mail, tokenService, config, key), tokenService, hasher, db, null!, config, key, mail) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };
        Assert.IsType<OkResult>(await controller.RequestPasswordRecovery(new("other@example.invalid"), default));
        Assert.Null(mail.Code);
        Assert.IsType<UnauthorizedResult>(await controller.RecoverPassword(new("other@example.invalid", "123456", "new-password-123"), default));
        Assert.IsType<OkResult>(await controller.RequestPasswordRecovery(new(user.Email), default));
        Assert.NotNull(mail.Code);
        Assert.IsType<UnauthorizedResult>(await controller.RecoverPassword(new(user.Email, "wrong", "new-password-123"), default));
        Assert.IsType<NoContentResult>(await controller.RecoverPassword(new(user.Email, mail.Code!, "new-password-123"), default));
        Assert.IsType<UnauthorizedResult>(await controller.RecoverPassword(new(user.Email, mail.Code!, "another-password-123"), default));
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(user, user.PasswordHash!, "new-password-123"));
        Assert.NotNull((await db.RefreshTokens.SingleAsync()).RevokedAtUtc);
        Assert.IsType<OkResult>(await controller.RequestPasswordRecovery(new(user.Email), default));
        var secondCode = mail.Code!;
        for (var i = 0; i < 5; i++) Assert.IsType<UnauthorizedResult>(await controller.RecoverPassword(new(user.Email, "wrong", "new-password-123"), default));
        Assert.IsType<UnauthorizedResult>(await controller.RecoverPassword(new(user.Email, secondCode, "new-password-123"), default));
        Assert.IsType<OkResult>(await controller.RequestPasswordRecovery(new(user.Email), default));
        var lastCode = mail.Code!;
        if (secondCode != lastCode) Assert.IsType<UnauthorizedResult>(await controller.RecoverPassword(new(user.Email, secondCode, "new-password-123"), default));
        var currentOtp = await db.OtpCodes.SingleAsync(x => x.ConsumedAtUtc == null);
        currentOtp.ExpiresAtUtc = DateTime.UtcNow.AddSeconds(-1); await db.SaveChangesAsync();
        Assert.IsType<UnauthorizedResult>(await controller.RecoverPassword(new(user.Email, lastCode, "new-password-123"), default));
    }
}
