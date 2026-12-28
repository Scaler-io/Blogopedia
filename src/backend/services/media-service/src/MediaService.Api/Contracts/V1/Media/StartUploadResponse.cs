namespace MediaService.Api.Contracts.V1.Media;

public sealed class StartUploadResponse
{
    public string MediaId { get; set; } = string.Empty;

    public string UploadUrl { get; set; } = string.Empty;

    public Dictionary<string, string> RequiredHeaders { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public DateTimeOffset ExpiresAt { get; set; }
}
