namespace Gateway.Api.Services.Import;

public sealed class ImportPreviewInput
{
    public string OpenApiUrl { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string? Slug { get; set; }

    public RouteMode RouteMode { get; set; } = RouteMode.Operation;

    public string? PathPrefix { get; set; }

    public string? DefaultAuthPolicy { get; set; }
}
