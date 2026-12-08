using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Security.Claims;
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
builder.Services.AddHealthChecks();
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
                if (context.Principal?.FindFirstValue("auth_method") != "password") context.Fail("Invalid authentication method.");
                if (string.IsNullOrWhiteSpace(email) || !AdminAccess.IsAllowedEmail(builder.Configuration, email))
                {
                    context.Fail("Admin email is not allowed.");
                }

                var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                var db = context.HttpContext.RequestServices.GetRequiredService<ZytonaaDbContext>();
                var firstLogin = context.Principal?.FindFirstValue("scope") == "change_password";
                if (!Guid.TryParse(id, out var userId) || !await db.AdminUsers.AsNoTracking().AnyAsync(x => x.Id == userId && x.IsActive && x.Email == email && x.PasswordHash != null && x.MustChangePassword == firstLogin, context.HttpContext.RequestAborted))
                {
                    context.Fail("Admin account is not active.");
                }
            }
        };
    });

builder.Services.AddAuthorization(AdminAuthorizationOptions.AddAdminPolicies);
builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IPasswordHasher<Zytonaa.Api.Entities.AdminUser>, PasswordHasher<Zytonaa.Api.Entities.AdminUser>>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IFileStorageService, FileStorageService>();

var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? ["http://localhost:4200"];
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.WithOrigins(allowedOrigins)
            .AllowCredentials()
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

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
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<AuditLogMiddleware>();
app.MapControllers();
app.MapHealthChecks("/health");

if (app.Configuration.GetValue("Database:RunMigrationsOnStartup", false))
{
    await DbSeeder.SeedAsync(app.Services);
}

app.Run();
