namespace MediaService.Api.Contracts.V1.Media;

public sealed class StartUploadRequest
{
    public string Kind { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }
}
