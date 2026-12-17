using Blogopedia.Contracts.Http;

namespace Blogopedia.Hosting;

public sealed class BadRequestErrorExample : IOpenApiExample<ErrorResponse>
{
    public ErrorResponse GetExample() => SharedErrorExampleFactory.Create(ErrorCodes.BadRequest, "The request is invalid.");
}

public sealed class UnauthorizedErrorExample : IOpenApiExample<ErrorResponse>
{
    public ErrorResponse GetExample() => SharedErrorExampleFactory.Create(ErrorCodes.Unauthorized, "Authentication is required.");
}

public sealed class ForbiddenErrorExample : IOpenApiExample<ErrorResponse>
{
    public ErrorResponse GetExample() => SharedErrorExampleFactory.Create(ErrorCodes.Forbidden, "The caller is not allowed to perform this action.");
}

public sealed class NotFoundErrorExample : IOpenApiExample<ErrorResponse>
{
    public ErrorResponse GetExample() => SharedErrorExampleFactory.Create(ErrorCodes.NotFound, "The requested resource was not found.");
}

public sealed class ConflictErrorExample : IOpenApiExample<ErrorResponse>
{
    public ErrorResponse GetExample() => SharedErrorExampleFactory.Create(ErrorCodes.Conflict, "The request conflicts with the current resource state.");
}

public sealed class ValidationFailedErrorExample : IOpenApiExample<ErrorResponse>
{
    public ErrorResponse GetExample() => new()
    {
        TraceId = "00-example-trace-id",
        Code = ErrorCodes.ValidationFailed,
        Message = "One or more validation errors occurred.",
        Details =
        [
            new ErrorDetail { Field = "title", Issue = "Title is required." }
        ]
    };
}

public sealed class InternalServerErrorExample : IOpenApiExample<ErrorResponse>
{
    public ErrorResponse GetExample() => SharedErrorExampleFactory.Create(ErrorCodes.InternalError, "An unexpected error occurred.");
}

file static class SharedErrorExampleFactory
{
    public static ErrorResponse Create(string code, string message) => new()
    {
        TraceId = "00-example-trace-id",
        Code = code,
        Message = message,
        Details = []
    };
}
