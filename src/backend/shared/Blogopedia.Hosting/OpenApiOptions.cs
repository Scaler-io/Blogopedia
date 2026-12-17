using Blogopedia.Contracts.Constants;

namespace Blogopedia.Hosting;

public sealed class OpenApiOptions
{
    public const string SectionName = "OpenApi";

    public bool Enabled { get; set; } = true;

    public string Title { get; set; } = "Blogopedia API";

    public string Description { get; set; } = string.Empty;

    public string[] Versions { get; set; } = [ApiVersions.V1];

    public bool PersistAuthorization { get; set; } = true;

    public IReadOnlyList<string> GetDocumentNames()
    {
        var versions = Versions is { Length: > 0 } ? Versions : [ApiVersions.V1];
        return versions
            .Select(ApiVersions.Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
