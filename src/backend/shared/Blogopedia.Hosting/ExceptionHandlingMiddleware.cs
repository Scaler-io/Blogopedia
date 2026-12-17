using System.Text.Json;
using Blogopedia.Contracts.Http;
using Blogopedia.Observability;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;

namespace Blogopedia.Hosting;

public sealed class ExceptionHandlingMiddleware(
    RequestDelegate next,
    Serilog.ILogger logger,
    IHostEnvironment environment)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task InvokeAsync(HttpContext context)
    {
        logger.Here().MethodEntered();
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            logger.Here().Error(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteErrorAsync(context, exception);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private async Task WriteErrorAsync(HttpContext context, Exception exception)
    {
        if (context.Response.HasStarted)
        {
            throw exception;
        }

        context.Response.Clear();
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        context.Response.ContentType = "application/json";

        var payload = new ErrorResponse
        {
            TraceId = context.TraceIdentifier,
            Code = ErrorCodes.InternalError,
            Message = environment.IsDevelopment() ? exception.Message : "An unexpected error occurred.",
            Details = []
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }
}
