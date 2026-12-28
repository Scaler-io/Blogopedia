using System.Text.RegularExpressions;
using Blogopedia.Contracts.Constants;
using Microsoft.AspNetCore.Http;

namespace Gateway.Api.Services.Proxy;

public static partial class PublicApiPath
{
    public static bool RequiresApiVersion(PathString path)
    {
        var value = path.Value;
        if (string.IsNullOrEmpty(value) || value == "/")
        {
            return false;
        }

        return !value.StartsWith("/api/", StringComparison.OrdinalIgnoreCase)
            && !value.Equals("/api", StringComparison.OrdinalIgnoreCase)
            && !value.StartsWith("/internal/", StringComparison.OrdinalIgnoreCase)
            && !value.Equals("/internal", StringComparison.OrdinalIgnoreCase)
            && !value.StartsWith("/health", StringComparison.OrdinalIgnoreCase)
            && !value.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase)
            && !value.StartsWith("/openapi", StringComparison.OrdinalIgnoreCase);
    }

    public static bool TryReadVersion(string? headerValue, out string version)
    {
        version = string.Empty;
        if (string.IsNullOrWhiteSpace(headerValue))
        {
            return false;
        }

        var normalized = ApiVersions.Normalize(headerValue);
        if (!VersionPattern().IsMatch(normalized))
        {
            return false;
        }

        version = normalized;
        return true;
    }

    public static PathString ToDestinationPath(PathString publicPath, string version) =>
        new($"/api/{version}{publicPath.Value}");

    [GeneratedRegex("^v[0-9]+$", RegexOptions.CultureInvariant)]
    private static partial Regex VersionPattern();
}
