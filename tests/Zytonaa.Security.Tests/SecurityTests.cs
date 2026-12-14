using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using Zytonaa.Api.Data;
using Zytonaa.Api.Middleware;
using Zytonaa.Api.Security;
using Zytonaa.Api.Services;

namespace Zytonaa.Security.Tests;

public class SecurityTests
{
    [Fact]
    public void StrongerPasswordPolicyRetainsLegacyVerificationAndRequestsRehash()
    {
        var user = new Zytonaa.Api.Entities.AdminUser();
        var legacy = new Microsoft.AspNetCore.Identity.PasswordHasher<Zytonaa.Api.Entities.AdminUser>();
        var hash = legacy.HashPassword(user,"synthetic-test-password");
        var options = new Microsoft.AspNetCore.Identity.PasswordHasherOptions();
        PasswordHashingPolicy.Configure(options);
        var current = new Microsoft.AspNetCore.Identity.PasswordHasher<Zytonaa.Api.Entities.AdminUser>(Options.Create(options));
        Assert.Equal(Microsoft.AspNetCore.Identity.PasswordVerificationResult.SuccessRehashNeeded,current.VerifyHashedPassword(user,hash,"synthetic-test-password"));
        var upgraded=current.HashPassword(user,"synthetic-test-password");
        Assert.Equal(220_000u,System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(Convert.FromBase64String(upgraded).AsSpan(5,4)));
        Assert.Equal(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Success,current.VerifyHashedPassword(user,upgraded,"synthetic-test-password"));
    }
    private static readonly IConfiguration Config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["Cors:AllowedOrigins:0"]="http://localhost:4200" }).Build();

    [Theory]
    [InlineData(".png", "image/png", SKEncodedImageFormat.Png)]
    [InlineData(".jpg", "image/jpeg", SKEncodedImageFormat.Jpeg)]
    [InlineData(".webp", "image/webp", SKEncodedImageFormat.Webp)]
    public async Task ValidImagesFullyDecodeWithoutChangingBytes(string extension, string mime, SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(2, 2);
        bitmap.Erase(SKColors.Green);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        var bytes = data.ToArray();
        var before = bytes.ToArray();
        await UploadValidation.ValidateImageAsync(bytes, extension, mime, Config, default);
        Assert.Equal(before, bytes);
        await Assert.ThrowsAsync<RequestValidationException>(() => UploadValidation.ValidateImageAsync(bytes[..(bytes.Length / 2)], extension, mime, Config, default));
        await Assert.ThrowsAsync<RequestValidationException>(() => UploadValidation.ValidateImageAsync(bytes[..^2], extension, mime, Config, default));
    }

    [Theory]
    [InlineData(".png", "image/jpeg")]
    [InlineData(".jpg", "image/png")]
    [InlineData(".webp", "image/webp")]
    public async Task MismatchedFormatsRejected(string extension, string mime)
    {
        using var bitmap = new SKBitmap(1, 1);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        await Assert.ThrowsAsync<RequestValidationException>(() => UploadValidation.ValidateImageAsync(data.ToArray(), extension, mime, Config, default));
    }

    [Theory]
    [InlineData(SKEncodedImageFormat.Png,".png","image/png")]
    [InlineData(SKEncodedImageFormat.Jpeg,".jpg","image/jpeg")]
    [InlineData(SKEncodedImageFormat.Webp,".webp","image/webp")]
    public async Task DimensionsAndPixelBudgetApplyToEveryFormat(SKEncodedImageFormat format,string extension,string mime)
    {
        using var bitmap = new SKBitmap(20, 10);
        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(format, 90);
        foreach (var setting in new[] { "MaxImageWidth", "MaxImageHeight", "MaxDecodedPixels" })
        {
            var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?> { ["FileStorage:"+setting]="5" }).Build();
            await Assert.ThrowsAsync<RequestValidationException>(() => UploadValidation.ValidateImageAsync(data.ToArray(),extension,mime,config,default));
        }
    }

    [Fact]
    public void PdfSignatureAloneIsInsufficient()
    {
        Assert.Throws<RequestValidationException>(()=>UploadValidation.ValidatePdf("%PDF-fake"u8.ToArray()));
        UploadValidation.ValidatePdf("%PDF-1.4\ntrailer\n%%EOF"u8.ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ErrorsDoNotDiscloseFrameworkOrDatabaseDetails(bool database)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();
        Exception error = database ? new DbUpdateException("secret-canary") : new InvalidOperationException("secret-canary");
        await new ExceptionHandlingMiddleware(_=>throw error,NullLogger<ExceptionHandlingMiddleware>.Instance).InvokeAsync(context);
        context.Response.Body.Position=0;
        var body=await new StreamReader(context.Response.Body).ReadToEndAsync();
        Assert.DoesNotContain("secret-canary",body);
        Assert.Equal(database ? 400 : 500,context.Response.StatusCode);
    }

    [Fact]
    public async Task HeadersCoverErrorsAndAuthResponses()
    {
        var context=new DefaultHttpContext(); context.Request.Path="/api/auth/me";
        await new SecurityHeadersMiddleware(_=>Task.CompletedTask,Config).InvokeAsync(context);
        Assert.Equal("nosniff",context.Response.Headers.XContentTypeOptions);
        Assert.Equal("no-store",context.Response.Headers.CacheControl);
        Assert.Contains("frame-ancestors 'self'",context.Response.Headers.ContentSecurityPolicy.ToString());
        Assert.DoesNotContain("*",context.Response.Headers.ContentSecurityPolicy.ToString());
    }

    [Theory]
    [InlineData(AuthPolicies.AdminOnly)]
    [InlineData(AuthPolicies.ManageContent)]
    [InlineData(AuthPolicies.ManageUsers)]
    public async Task NonAdminRoleCannotUseAdminPermissions(string policy)
    {
        var services=new Microsoft.Extensions.DependencyInjection.ServiceCollection();
        Microsoft.Extensions.DependencyInjection.LoggingServiceCollectionExtensions.AddLogging(services);
        services.AddAuthorization(AdminAuthorizationOptions.AddAdminPolicies);
        using var provider=Microsoft.Extensions.DependencyInjection.ServiceCollectionContainerBuilderExtensions.BuildServiceProvider(services);
        var auth=Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<IAuthorizationService>(provider);
        var user=new ClaimsPrincipal(new ClaimsIdentity(new[]{new Claim(ClaimTypes.Role,"Reader")}.Concat(AdminPermissions.All.Select(p=>new Claim("permission",p))),"test"));
        Assert.False((await auth.AuthorizeAsync(user,null,policy)).Succeeded);
    }

    [Fact]
    public async Task UnavailableSqlReturnsUnhealthyWithoutDetails()
    {
        await using var db=new ZytonaaDbContext(new DbContextOptionsBuilder<ZytonaaDbContext>().UseSqlServer("Server=127.0.0.1,1;Database=Step7Unavailable;Integrated Security=true;Connect Timeout=1;ConnectRetryCount=0;Encrypt=false").Options);
        var result=await new DatabaseReadinessCheck(db).CheckHealthAsync(new HealthCheckContext());
        Assert.Equal(HealthStatus.Unhealthy,result.Status);
        Assert.Null(result.Exception); Assert.Null(result.Description); Assert.Empty(result.Data);
    }
}
