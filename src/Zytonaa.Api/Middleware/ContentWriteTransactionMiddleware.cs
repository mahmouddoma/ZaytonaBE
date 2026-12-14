using Zytonaa.Api.Data;
using Zytonaa.Api.Services;

namespace Zytonaa.Api.Middleware;

public sealed class ContentWriteTransactionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ZytonaaDbContext db, UploadTracker uploads)
    {
        if (!context.Request.Path.StartsWithSegments("/api/admin") || context.Request.Path.StartsWithSegments("/api/admin/users") ||
            !(HttpMethods.IsPost(context.Request.Method) || HttpMethods.IsPut(context.Request.Method) || HttpMethods.IsPatch(context.Request.Method) || HttpMethods.IsDelete(context.Request.Method)))
        { await next(context); return; }
        var committed = false;
        var responseBody = context.Response.Body;
        await using var bufferedResponse = new MemoryStream();
        context.Response.Body = bufferedResponse;
        await using var transaction = await db.Database.BeginTransactionAsync(context.RequestAborted);
        try
        {
            await next(context);
            if (context.Response.StatusCode < 400)
            {
                await transaction.CommitAsync(context.RequestAborted);
                committed = true;
            }
            else await transaction.RollbackAsync(CancellationToken.None);
            context.Response.Body = responseBody;
            bufferedResponse.Position = 0;
            await bufferedResponse.CopyToAsync(responseBody, context.RequestAborted);
        }
        finally
        {
            context.Response.Body = responseBody;
            if (!committed)
                foreach (var file in uploads.Paths) if (File.Exists(file)) File.Delete(file);
        }
    }
}
