using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IdentityServer.Host.Pages;

public static class AuthFormResults
{
    public const string RequestedWithHeader = "X-Requested-With";
    public const string AjaxHeaderValue = "XMLHttpRequest";

    public static bool IsAjax(HttpRequest request)
    {
        if (string.Equals(request.Headers[RequestedWithHeader], AjaxHeaderValue, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return request.Headers.Accept.Any(value =>
            value?.Contains("application/json", StringComparison.OrdinalIgnoreCase) == true);
    }

    public static IActionResult Complete(
        this PageModel page,
        IActionResult result,
        string? completedMessage = null,
        string? statusMessage = null,
        int? retryAfterSeconds = null)
    {
        if (!IsAjax(page.Request))
        {
            return result;
        }

        var redirectUrl = ResolveRedirectUrl(page, result);
        if (redirectUrl is not null)
        {
            return new JsonResult(new AuthFormResponse
            {
                Ok = true,
                RedirectUrl = redirectUrl
            });
        }

        if (result is PageResult or PartialViewResult || result is null)
        {
            if (!page.ModelState.IsValid)
            {
                return new JsonResult(BuildErrorResponse(page, retryAfterSeconds))
                {
                    StatusCode = StatusCodes.Status400BadRequest
                };
            }

            return new JsonResult(new AuthFormResponse
            {
                Ok = true,
                Completed = !string.IsNullOrWhiteSpace(completedMessage),
                Message = completedMessage,
                StatusMessage = statusMessage,
                RetryAfterSeconds = retryAfterSeconds
            });
        }

        return result;
    }

    private static AuthFormResponse BuildErrorResponse(PageModel page, int? retryAfterSeconds)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var formErrors = new List<string>();

        foreach (var entry in page.ModelState)
        {
            var messages = entry.Value?.Errors
                .Select(error => error.ErrorMessage)
                .Where(message => !string.IsNullOrWhiteSpace(message))
                .ToArray() ?? [];
            if (messages.Length == 0)
            {
                continue;
            }

            if (string.IsNullOrWhiteSpace(entry.Key))
            {
                formErrors.AddRange(messages);
                continue;
            }

            errors[entry.Key] = messages;
        }

        return new AuthFormResponse
        {
            Ok = false,
            Errors = errors,
            FormErrors = formErrors,
            RetryAfterSeconds = retryAfterSeconds
        };
    }

    private static string? ResolveRedirectUrl(PageModel page, IActionResult result)
    {
        var url = result switch
        {
            RedirectResult redirect => redirect.Url,
            LocalRedirectResult local => local.Url,
            RedirectToPageResult toPage => page.Url.Page(toPage.PageName, toPage.PageHandler, toPage.RouteValues),
            _ => null
        };

        url = ExpandAppRelativeUrl(page, url);
        return IsSafeRedirect(url) ? url : url is null ? null : "/";
    }

    private static string? ExpandAppRelativeUrl(PageModel page, string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !url.StartsWith("~/", StringComparison.Ordinal))
        {
            return url;
        }

        return page.Url.Content(url) ?? "/";
    }

    private static bool IsSafeRedirect(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || url.StartsWith("//", StringComparison.Ordinal))
        {
            return false;
        }

        if (url.StartsWith('/'))
        {
            return true;
        }

        return Uri.TryCreate(url, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
    }
}

public sealed class AuthFormResponse
{
    public bool Ok { get; init; }

    public bool Completed { get; init; }

    public string? RedirectUrl { get; init; }

    public string? Message { get; init; }

    public string? StatusMessage { get; init; }

    public int? RetryAfterSeconds { get; init; }

    public Dictionary<string, string[]> Errors { get; init; } = new(StringComparer.Ordinal);

    public List<string> FormErrors { get; init; } = [];
}
