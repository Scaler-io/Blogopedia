namespace Blogopedia.Contracts.Constants;

public static class ApiVersions
{
    public const string V1 = "v1";

    public const string Current = V1;

    public static string Normalize(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            return V1;
        }

        var value = version.Trim().ToLowerInvariant();
        return value.StartsWith('v') ? value : $"v{value}";
    }

    public static bool MatchesPath(string? relativePath, string version)
    {
        var normalized = Normalize(version);
        var path = (relativePath ?? string.Empty).Trim('/');
        return path.Equals($"api/{normalized}", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith($"api/{normalized}/", StringComparison.OrdinalIgnoreCase);
    }
}
