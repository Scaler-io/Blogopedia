using System.Text.Json;
using Blogopedia.Contracts.Http;
using Blogopedia.Observability;
using FluentValidation;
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
            var error = ToApiError(exception);
            if (error.Type == ApiErrorType.Internal)
            {
                logger.Here().Error(exception, "Unhandled exception for {Method} {Path}", context.Request.Method, context.Request.Path);
            }
            else
            {
                logger.Here().Warning("Request failed with {ErrorCode} for {Method} {Path}", error.Code, context.Request.Method, context.Request.Path);
            }

            await WriteErrorAsync(context, exception, error);
        }
        finally
        {
            logger.Here().MethodExited();
        }
    }

    private ApiError ToApiError(Exception exception) => exception switch
    {
        ApiException apiException => apiException.Error,
        ValidationException validationException => ApiError.Validation(ToDetails(validationException)),
        _ => environment.IsDevelopment() ? ApiError.Internal(exception.Message) : ApiError.Internal()
    };

    private static ErrorDetail[] ToDetails(ValidationException exception) =>
        exception.Errors
            .Select(failure => new ErrorDetail
            {
                Field = ToCamelCasePath(failure.PropertyName),
                Issue = failure.ErrorMessage
            })
            .ToArray();

    private static string ToCamelCasePath(string propertyName) =>
        string.Join('.', propertyName.Split('.').Select(JsonNamingPolicy.CamelCase.ConvertName));

    private static async Task WriteErrorAsync(HttpContext context, Exception exception, ApiError error)
    {
        if (context.Response.HasStarted)
        {
            throw exception;
        }

        context.Response.Clear();
        context.Response.StatusCode = ApiErrorResponses.StatusCodeFor(error.Type);
        context.Response.ContentType = "application/json";

        var payload = ApiErrorResponses.Create(error, context.TraceIdentifier);
        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }
}
