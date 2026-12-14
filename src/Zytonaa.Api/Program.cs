using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Security.Claims;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;
using Zytonaa.Api.Data;
using Zytonaa.Api.Data.Seed;
using Zytonaa.Api.Middleware;
using Zytonaa.Api.Security;
using Zytonaa.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

builder.Services.AddControllers();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("otp-verification", context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
    options.AddPolicy("password-login", context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
    options.AddPolicy("contact", context =>
        RateLimitPartition.GetFixedWindowLimiter(context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(10), QueueLimit = 0 }));
});
builder.Services.AddHealthChecks().AddCheck<DatabaseReadinessCheck>("database", tags: ["ready"]);
builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
builder.Services.AddHsts(options => { options.MaxAge = TimeSpan.FromDays(180); options.IncludeSubDomains = false; });
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    // Empty trust is safe because forwarded headers are enabled only with explicit proxies below.
    options.KnownProxies.Clear();
    options.KnownIPNetworks.Clear();
    foreach (var proxy in builder.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? [])
        options.KnownProxies.Add(IPAddress.Parse(proxy));
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "Zytonaa API", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter a valid JWT access token."
    });
});

builder.Services.AddDbContext<ZytonaaDbContext>(options =>
{
    if (builder.Environment.IsDevelopment() && builder.Configuration.GetValue<bool>("Database:UseSqlite"))
        options.UseSqlite(builder.Configuration.GetConnectionString("LocalSqlite"));
    else
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});

var signingKeyValue = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(signingKeyValue) || Encoding.UTF8.GetByteCount(signingKeyValue) < 32)
{
    throw new InvalidOperationException("Jwt:SigningKey");
}
var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKeyValue));
builder.Services.AddSingleton(signingKey);
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = signingKey,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var email = context.Principal?.FindFirstValue(ClaimTypes.Email);
                if (context.Principal?.FindFirstValue("auth_method") != "password")
                {
                    context.Fail("Invalid authentication method.");
                    return;
                }
                if (string.IsNullOrWhiteSpace(email) || !AdminAccess.IsAllowedEmail(builder.Configuration, email))
                {
                    context.Fail("Admin email is not allowed.");
                    return;
                }

                var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var db = context.HttpContext.RequestServices.GetRequiredService<ZytonaaDbContext>();
                var firstLogin = context.Principal?.FindFirstValue("scope") == "change_password";
                if (!firstLogin)
                {
                    if (!Guid.TryParse(id, out var sessionUserId) ||
                        !await AdminSessionValidation.IsCurrentAsync(db, sessionUserId, email,
                            context.Principal?.FindFirstValue("session"), context.HttpContext.RequestAborted))
                        context.Fail("Session is no longer active.");
                    return;
                }
                var user = Guid.TryParse(id, out var userId)
                    ? await db.AdminUsers.AsNoTracking().FirstOrDefaultAsync(x => x.Id == userId, context.HttpContext.RequestAborted)
                    : null;
                if (user is null || !user.IsActive || user.RoleName != "Admin" || user.Email != email || user.PasswordHash is null || user.MustChangePassword != firstLogin)
                {
                    context.Fail("Admin account is not active.");
                    return;
                }

                var tokens = context.HttpContext.RequestServices.GetRequiredService<ITokenService>();
                if (firstLogin)
                {
                    // A setup token must not become valid again after a password reset.
                    if (context.Principal?.FindFirstValue("password_version") != tokens.HashToken(user.PasswordHash))
                        context.Fail("Password setup token is no longer valid.");
                }
            }
        };
    });

builder.Services.AddAuthorization(AdminAuthorizationOptions.AddAdminPolicies);
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IPasswordHasher<Zytonaa.Api.Entities.AdminUser>, PasswordHasher<Zytonaa.Api.Entities.AdminUser>>();
builder.Services.Configure<PasswordHasherOptions>(PasswordHashingPolicy.Configure);
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IFileStorageService, FileStorageService>();
builder.Services.AddScoped<UploadTracker>();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:4200"];
if (allowedOrigins.Any(origin => origin.Contains('*') || !Uri.TryCreate(origin, UriKind.Absolute, out var uri) || !string.IsNullOrEmpty(uri.UserInfo) || uri.GetLeftPart(UriPartial.Authority) != origin ||
    (uri.Scheme != "https" && !(builder.Environment.IsDevelopment() && uri.Scheme == "http" && uri.IsLoopback))))
    throw new InvalidOperationException("Cors:AllowedOrigins must contain explicit HTTPS origins (loopback HTTP is development-only).");
if (!builder.Environment.IsDevelopment())
{
    if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("DefaultConnection")) ||
        string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Issuer"]) || string.IsNullOrWhiteSpace(builder.Configuration["Jwt:Audience"]) ||
        signingKeyValue.Contains("change", StringComparison.OrdinalIgnoreCase) || signingKeyValue.Contains("example", StringComparison.OrdinalIgnoreCase) ||
        Enumerable.Range(1, signingKeyValue.Length / 2).Any(period =>
            Enumerable.Range(period, signingKeyValue.Length - period).All(i => signingKeyValue[i] == signingKeyValue[i % period])))
        throw new InvalidOperationException("Production database and JWT configuration must be provisioned.");
    if (string.IsNullOrWhiteSpace(builder.Configuration["AllowedHosts"]) || builder.Configuration["AllowedHosts"]!.Contains('*'))
        throw new InvalidOperationException("Production AllowedHosts must be explicitly provisioned.");
}
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowCredentials()
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

if ((builder.Configuration.GetSection("ReverseProxy:KnownProxies").Get<string[]>() ?? []).Length > 0) app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseHttpsRedirection();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

var staticFileContentTypes = new FileExtensionContentTypeProvider();
staticFileContentTypes.Mappings[".webp"] = "image/webp";

// PDF uploads are public only while referenced by an active catalog entry.
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/uploads/pdfs"))
    {
        var path = context.Request.Path.Value ?? string.Empty;
        var db = context.RequestServices.GetRequiredService<ZytonaaDbContext>();
        if (!await db.PdfFiles.AsNoTracking().AnyAsync(x => x.IsActive && x.FileUrl == path, context.RequestAborted))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }
    }
    await next();
});

app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = staticFileContentTypes,
    OnPrepareResponse = context =>
    {
        context.Context.Response.Headers.TryAdd("X-Content-Type-Options", "nosniff");
    }
});

app.UseCors("Frontend");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<ContentWriteTransactionMiddleware>();
app.UseMiddleware<AuditLogMiddleware>();
app.MapControllers();
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = registration => registration.Tags.Contains("ready") });

if (app.Configuration.GetValue("Database:RunMigrationsOnStartup", false))
{
    await DbSeeder.SeedAsync(app.Services);
}

app.Run();
