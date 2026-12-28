namespace Blogopedia.Contracts.Http;

public sealed class ApiError
{
    private ApiError(ApiErrorType type, string code, string message, IReadOnlyList<ErrorDetail> details)
    {
        Type = type;
        Code = code;
        Message = message;
        Details = details;
    }

    public ApiErrorType Type { get; }

    public string Code { get; }

    public string Message { get; }

    public IReadOnlyList<ErrorDetail> Details { get; }

    public static ApiError BadRequest(string message = "The request is invalid.", string code = ErrorCodes.BadRequest) =>
        new(ApiErrorType.BadRequest, code, message, []);

    public static ApiError Unauthorized(string message = "Authentication is required.", string code = ErrorCodes.Unauthorized) =>
        new(ApiErrorType.Unauthorized, code, message, []);

    public static ApiError Forbidden(string message = "The caller is not allowed to perform this action.", string code = ErrorCodes.Forbidden) =>
        new(ApiErrorType.Forbidden, code, message, []);

    public static ApiError NotFound(string message = "The requested resource was not found.", string code = ErrorCodes.NotFound) =>
        new(ApiErrorType.NotFound, code, message, []);

    public static ApiError Conflict(string message = "The request conflicts with the current resource state.", string code = ErrorCodes.Conflict) =>
        new(ApiErrorType.Conflict, code, message, []);

    public static ApiError Validation(IReadOnlyList<ErrorDetail> details, string message = "One or more validation errors occurred.") =>
        new(ApiErrorType.Validation, ErrorCodes.ValidationFailed, message, details);

    public static ApiError Validation(string message, string code, IReadOnlyList<ErrorDetail>? details = null) =>
        new(ApiErrorType.Validation, code, message, details ?? []);

    public static ApiError Internal(string message = "An unexpected error occurred.") =>
        new(ApiErrorType.Internal, ErrorCodes.InternalError, message, []);
}
