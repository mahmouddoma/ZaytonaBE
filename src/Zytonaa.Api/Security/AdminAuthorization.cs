using Microsoft.AspNetCore.Authorization;
using Zytonaa.Api.Services;

namespace Zytonaa.Api.Security;

public static class AdminPermissions
{
    public const string DashboardRead = "dashboard:read";
    public const string ContentWrite = "content:write";
    public const string TranslationsManage = "translations:manage";
    public const string MessagesManage = "messages:manage";
    public const string UsersManage = "users:manage";
    public const string AuditRead = "audit:read";

    public static readonly string[] All =
    [
        DashboardRead,
        ContentWrite,
        TranslationsManage,
        MessagesManage,
        UsersManage,
        AuditRead
    ];
}

public static class AuthPolicies
{
    public const string AdminOnly = "AdminOnly";
    public const string DashboardRead = "DashboardRead";
    public const string ManageContent = "ManageContent";
    public const string ManageTranslations = "ManageTranslations";
    public const string ManageMessages = "ManageMessages";
    public const string ManageUsers = "ManageUsers";
    public const string ReadAudit = "ReadAudit";
}

public static class AdminAuthorizationOptions
{
    public static void AddAdminPolicies(AuthorizationOptions options)
    {
        options.AddPolicy(AuthPolicies.AdminOnly, policy => policy.RequireRole("Admin"));
        options.AddPolicy(AuthPolicies.DashboardRead, policy => RequireAdminPermission(policy, AdminPermissions.DashboardRead));
        options.AddPolicy(AuthPolicies.ManageContent, policy => RequireAdminPermission(policy, AdminPermissions.ContentWrite));
        options.AddPolicy(AuthPolicies.ManageTranslations, policy => RequireAdminPermission(policy, AdminPermissions.TranslationsManage));
        options.AddPolicy(AuthPolicies.ManageMessages, policy => RequireAdminPermission(policy, AdminPermissions.MessagesManage));
        options.AddPolicy(AuthPolicies.ManageUsers, policy => RequireAdminPermission(policy, AdminPermissions.UsersManage));
        options.AddPolicy(AuthPolicies.ReadAudit, policy => RequireAdminPermission(policy, AdminPermissions.AuditRead));
    }

    private static void RequireAdminPermission(AuthorizationPolicyBuilder policy, string permission)
    {
        policy.RequireRole("Admin");
        policy.RequireClaim("permission", permission);
    }
}

public static class AdminAccess
{
    public static string NormalizeEmail(string email)
    {
        email = email.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || email.Length > 256)
        {
            throw new RequestValidationException("A valid admin email is required.");
        }

        return email;
    }

    public static string[] GetAllowedEmails(IConfiguration configuration)
    {
        var configured = configuration.GetSection("Admin:AllowedEmails").Get<string[]>() ?? [];
        var fallback = configuration["Admin:InitialEmail"];

        return configured
            .Concat(string.IsNullOrWhiteSpace(fallback) ? [] : [fallback])
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(NormalizeEmail)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static bool IsAllowedEmail(IConfiguration configuration, string email)
    {
        var normalized = NormalizeEmail(email);
        var allowed = GetAllowedEmails(configuration);
        return allowed.Length > 0 && allowed.Contains(normalized, StringComparer.OrdinalIgnoreCase);
    }
}
