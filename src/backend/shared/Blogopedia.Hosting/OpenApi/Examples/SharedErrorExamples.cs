using Blogopedia.Contracts.Http;

namespace Blogopedia.Hosting;

public sealed class BadRequestErrorExample : IOpenApiExample<ErrorResponse>
{
    public ErrorResponse GetExample() => SharedErrorExampleFactory.Create(ApiError.BadRequest());
}

public sealed class UnauthorizedErrorExample : IOpenApiExample<ErrorResponse>
{
    public ErrorResponse GetExample() => SharedErrorExampleFactory.Create(ApiError.Unauthorized());
}

public sealed class ForbiddenErrorExample : IOpenApiExample<ErrorResponse>
{
    public ErrorResponse GetExample() => SharedErrorExampleFactory.Create(ApiError.Forbidden());
}

public sealed class NotFoundErrorExample : IOpenApiExample<ErrorResponse>
{
    public ErrorResponse GetExample() => SharedErrorExampleFactory.Create(ApiError.NotFound());
}

public sealed class ConflictErrorExample : IOpenApiExample<ErrorResponse>
{
    public ErrorResponse GetExample() => SharedErrorExampleFactory.Create(ApiError.Conflict());
}

public sealed class ValidationFailedErrorExample : IOpenApiExample<ErrorResponse>
{
    public ErrorResponse GetExample() => SharedErrorExampleFactory.Create(
        ApiError.Validation([new ErrorDetail { Field = "title", Issue = "Title is required." }]));
}

public sealed class InternalServerErrorExample : IOpenApiExample<ErrorResponse>
{
    public ErrorResponse GetExample() => SharedErrorExampleFactory.Create(ApiError.Internal());
}

file static class SharedErrorExampleFactory
{
    public static ErrorResponse Create(ApiError error) => ApiErrorResponses.Create(error, "00-example-trace-id");
}
