using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Zytonaa.Api.DTOs;
using Zytonaa.Api.Services;

namespace Zytonaa.Api.Middleware;

public sealed class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError("API failure {ExceptionType}; request {RequestId}", ex.GetType().Name, context.TraceIdentifier);
            if (context.Response.HasStarted) throw;
            await WriteErrorAsync(context, ex);
        }
    }

    private static async Task WriteErrorAsync(HttpContext context, Exception ex)
    {
        var status = ex switch
        {
            UnauthorizedAccessException => HttpStatusCode.Unauthorized,
            KeyNotFoundException => HttpStatusCode.NotFound,
            RequestValidationException when ex.Message.Contains("Too many", StringComparison.OrdinalIgnoreCase) => (HttpStatusCode)429,
            RequestValidationException => HttpStatusCode.BadRequest,
            BadHttpRequestException => HttpStatusCode.BadRequest,
            JsonException => HttpStatusCode.BadRequest,
            DbUpdateException => HttpStatusCode.BadRequest,
            _ => HttpStatusCode.InternalServerError
        };

        context.Response.StatusCode = (int)status;
        context.Response.ContentType = "application/json";

        var response = new ApiResponse<object>
        {
            Success = false,
            Message = ex is RequestValidationException ? ex.Message : ex is DbUpdateException ? "The change could not be saved. Check the submitted values." : status switch
            {
                HttpStatusCode.Unauthorized => "Authentication required.",
                HttpStatusCode.NotFound => "Resource not found.",
                HttpStatusCode.BadRequest => "Invalid request.",
                _ => "Unexpected server error."
            }
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }
}
