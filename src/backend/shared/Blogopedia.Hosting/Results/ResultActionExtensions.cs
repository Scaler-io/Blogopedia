using Blogopedia.Contracts.Http;
using Microsoft.AspNetCore.Mvc;

namespace Blogopedia.Hosting;

public static class ResultActionExtensions
{
    public static IActionResult OkOrFailure<T>(this ControllerBase controller, Result<T> result) =>
        result.IsSuccess ? controller.Ok(result.Value) : controller.Failure(result.Error);

    public static IActionResult CreatedOrFailure<T>(
        this ControllerBase controller,
        Result<T> result,
        string actionName,
        Func<T, object> routeValues) =>
        result.IsSuccess
            ? controller.CreatedAtAction(actionName, routeValues(result.Value), result.Value)
            : controller.Failure(result.Error);

    public static IActionResult NoContentOrFailure(this ControllerBase controller, Result result) =>
        result.IsSuccess ? controller.NoContent() : controller.Failure(result.Error);

    public static IActionResult Failure(this ControllerBase controller, ApiError error)
    {
        ArgumentNullException.ThrowIfNull(error);

        return new ObjectResult(ApiErrorResponses.Create(error, controller.HttpContext.TraceIdentifier))
        {
            StatusCode = ApiErrorResponses.StatusCodeFor(error.Type),
            ContentTypes = { "application/json" }
        };
    }
}
