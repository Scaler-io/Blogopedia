namespace Gateway.Api.Configuration;

public sealed class OpenApiImportOptions
{
    public const string SectionName = "Gateway:OpenApiImport";

    public string[] AllowedHosts { get; set; } = [];

    public int TimeoutSeconds { get; set; } = 10;

    public long MaxDocumentBytes { get; set; } = 5 * 1024 * 1024;
}
