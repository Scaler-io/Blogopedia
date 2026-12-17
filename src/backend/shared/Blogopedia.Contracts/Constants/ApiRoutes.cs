namespace Blogopedia.Contracts.Constants;

public static class ApiRoutes
{
    public static string For(string serviceSegment, string version = ApiVersions.V1)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(serviceSegment);
        return $"api/{ApiVersions.Normalize(version)}/{serviceSegment.Trim('/')}";
    }
}
