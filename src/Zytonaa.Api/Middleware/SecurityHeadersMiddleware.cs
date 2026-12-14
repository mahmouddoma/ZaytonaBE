namespace Zytonaa.Api.Middleware;

public sealed class SecurityHeadersMiddleware(RequestDelegate next, IConfiguration configuration)
{
    public Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;
        headers["X-Request-ID"] = context.TraceIdentifier;
        headers["X-Content-Type-Options"] = "nosniff";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        var ancestors = "'self' " + string.Join(' ', configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? []);
        headers["Content-Security-Policy"] = "default-src 'none'; base-uri 'none'; form-action 'none'; frame-ancestors " + ancestors;
        if (!context.Request.Path.StartsWithSegments("/uploads/pdfs")) headers["X-Frame-Options"] = "SAMEORIGIN";
        if (context.Request.Path.StartsWithSegments("/api/auth") || context.Request.Path.StartsWithSegments("/api/admin")) headers.CacheControl = "no-store";
        return next(context);
    }
}
