using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Routing;
using Zytonaa.Api.Data;
using Zytonaa.Api.Entities;

namespace Zytonaa.Api.Middleware;

public sealed class AuditLogMiddleware(RequestDelegate next, ILogger<AuditLogMiddleware> logger)
{
    private static readonly HashSet<string> AuditedMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        HttpMethods.Post,
        HttpMethods.Put,
        HttpMethods.Patch,
        HttpMethods.Delete
    };

    public async Task InvokeAsync(HttpContext context, ZytonaaDbContext db)
    {
        var shouldAudit = ShouldAudit(context);

        await next(context);

        if (!shouldAudit || context.Response.StatusCode >= StatusCodes.Status400BadRequest)
        {
            return;
        }

        var userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var adminUserId))
        {
            return;
        }

        try
        {
            var controller = context.GetRouteValue("controller")?.ToString();
            var action = context.GetRouteValue("action")?.ToString();
            var entityId = context.GetRouteValue("id")?.ToString();
            var path = context.Request.Path.Value ?? string.Empty;

            db.AuditLogs.Add(new AuditLog
            {
                AdminUserId = adminUserId,
                Action = $"{context.Request.Method} {path}",
                EntityName = controller,
                EntityId = entityId,
                IpAddress = context.Connection.RemoteIpAddress?.ToString(),
                DetailsJson = JsonSerializer.Serialize(new
                {
                    method = context.Request.Method,
                    path,
                    query = context.Request.QueryString.HasValue ? context.Request.QueryString.Value : null,
                    controller,
                    action,
                    statusCode = context.Response.StatusCode
                }, new JsonSerializerOptions(JsonSerializerDefaults.Web))
            });

            await db.SaveChangesAsync(context.RequestAborted);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not write audit log for {Method} {Path}.", context.Request.Method, context.Request.Path);
        }
    }

    private static bool ShouldAudit(HttpContext context)
    {
        if (!AuditedMethods.Contains(context.Request.Method))
        {
            return false;
        }

        if (context.User.Identity?.IsAuthenticated != true)
        {
            return false;
        }

        var path = context.Request.Path;
        return path.StartsWithSegments("/api/admin") || path.StartsWithSegments("/api/dashboard");
    }
}
