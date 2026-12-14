using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Zytonaa.Api.Data;
using Zytonaa.Api.DTOs;
using Zytonaa.Api.Entities;
using Zytonaa.Api.Security;
using Zytonaa.Api.Services;

namespace Zytonaa.Security.Tests;

// Deliberately fixed isolated SQL Server. No provider substitution or remote override.
public class SqlSessionTests
{
    private const string Connection="Server=(localdb)\\ZytonaaStep6Fresh;Database=ZytonaaStep6Fresh_Acceptance_20261210;Integrated Security=true;TrustServerCertificate=true;Connect Timeout=10";
    private static ZytonaaDbContext Open()=>new(new DbContextOptionsBuilder<ZytonaaDbContext>().UseSqlServer(Connection).Options);

    [Theory]
    [InlineData("logout")]
    [InlineData("reset")]
    [InlineData("deactivate")]
    [InlineData("password-change")]
    public async Task WaitingRefreshCannotUndoCommittedRevocation(string reason)
    {
        await using var setup=Open();
        var email=$"step7-{Guid.NewGuid():N}@example.invalid";
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Admin:AllowedEmails:0"]=email,["Jwt:Issuer"]="Step7.Sql",["Jwt:Audience"]="Step7.Sql.Admin" }).Build();
        var key=new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(64));
        var tokens=new TokenService(config,key);
        var user=new AdminUser { Email=email,Username=$"step7-{Guid.NewGuid():N}",DisplayName="Synthetic Step 7",PasswordHash="synthetic-hash",RoleName="Admin",IsActive=true,MustChangePassword=false };
        var raw=tokens.CreateRefreshToken();
        setup.AdminUsers.Add(user);
        setup.RefreshTokens.Add(new RefreshToken { AdminUserId=user.Id,TokenHash=tokens.HashToken(raw),ExpiresAtUtc=DateTime.UtcNow.AddDays(1) });
        await setup.SaveChangesAsync();
        try
        {
            await using var revoker=Open();
            await using var transaction=await AccountSessionLock.AcquireAsync(revoker,user.Id,default);
            var current=await revoker.AdminUsers.SingleAsync(x=>x.Id==user.Id);
            if(reason=="reset") { current.PasswordHash="reset-hash";current.MustChangePassword=true; }
            if(reason=="deactivate")current.IsActive=false;
            if(reason=="password-change")current.PasswordHash="changed-hash";
            await revoker.RefreshTokens.Where(x=>x.AdminUserId==user.Id).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.RevokedAtUtc,DateTime.UtcNow));
            await revoker.SaveChangesAsync();
            await using var refreshing=Open();
            var auth=new AuthService(refreshing,new DisabledEmail(),tokens,config,key);
            var pending=auth.RefreshAsync(raw,"127.0.0.1",default);
            // A real SQL request waits for the account lock while revocation is uncommitted.
            await transaction.CommitAsync();
            await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>pending);
            await using var verify=Open();
            Assert.False(await verify.RefreshTokens.AnyAsync(x=>x.AdminUserId==user.Id&&x.RevokedAtUtc==null));
            await verify.AdminUsers.Where(x=>x.Id==user.Id).ExecuteUpdateAsync(s=>s.SetProperty(x=>x.IsActive,true).SetProperty(x=>x.MustChangePassword,false));
            await Assert.ThrowsAsync<UnauthorizedAccessException>(()=>new AuthService(verify,new DisabledEmail(),tokens,config,key).RefreshAsync(raw,"127.0.0.1",default));
        }
        finally
        {
            await using var cleanup=Open();
            await cleanup.RefreshTokens.Where(x=>x.AdminUserId==user.Id).ExecuteDeleteAsync();
            await cleanup.AdminUsers.Where(x=>x.Id==user.Id).ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task IsolatedDatabaseReadinessIsHealthy()
    {
        await using var db=Open();
        Assert.Equal(Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy,(await new DatabaseReadinessCheck(db).CheckHealthAsync(new())).Status);
    }

    private sealed class DisabledEmail : IEmailSender
    {
        public Task<bool> SendOtpAsync(string email,string code,CancellationToken ct)=>throw new InvalidOperationException("OTP must remain unreachable.");
    }
}
