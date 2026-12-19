using Blogopedia.Contracts.Http;
using Microsoft.AspNetCore.Http;

namespace Blogopedia.Hosting;

internal static class ApiErrorResponses
{
    public static int StatusCodeFor(ApiErrorType type) => type switch
    {
        ApiErrorType.BadRequest => StatusCodes.Status400BadRequest,
        ApiErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
        ApiErrorType.Forbidden => StatusCodes.Status403Forbidden,
        ApiErrorType.NotFound => StatusCodes.Status404NotFound,
        ApiErrorType.Conflict => StatusCodes.Status409Conflict,
        ApiErrorType.Validation => StatusCodes.Status422UnprocessableEntity,
        _ => StatusCodes.Status500InternalServerError
    };

    public static ErrorResponse Create(ApiError error, string traceId) => new()
    {
        TraceId = traceId,
        Code = error.Code,
        Message = error.Message,
        Details = error.Details
    };
}
