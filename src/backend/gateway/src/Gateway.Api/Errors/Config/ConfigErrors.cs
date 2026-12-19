using Blogopedia.Contracts.Http;

namespace Gateway.Api.Errors.Config;

public static class ConfigErrors
{
    public static ApiError Invalid(IReadOnlyList<string> errors) => ApiError.Validation(
        errors.Select(error => new ErrorDetail { Field = "config", Issue = error }).ToArray(),
        "The proxy configuration is not valid.");
}
