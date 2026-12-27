namespace Blogopedia.Contracts.Constants;

public static class ApiRoutes
{
    public static string For(string serviceSegment, string version = ApiVersions.V1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceSegment);
        return $"api/{ApiVersions.Normalize(version)}/{serviceSegment.Trim('/')}";
    }

    public static string Internal(string serviceSegment, string version = ApiVersions.V1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceSegment);
        return $"internal/{ApiVersions.Normalize(version)}/{serviceSegment.Trim('/')}";
    }

    public static bool IsInternalPath(string? path)
    {
        var value = (path ?? string.Empty).Trim('/');
        return value.Equals("internal", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("internal/", StringComparison.OrdinalIgnoreCase);
    }
}
