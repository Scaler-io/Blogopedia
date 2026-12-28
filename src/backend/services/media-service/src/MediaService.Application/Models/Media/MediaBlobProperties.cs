namespace MediaService.Application.Models.Media;

public sealed class MediaBlobProperties
{
    public long SizeBytes { get; init; }

    public string ContentType { get; init; } = string.Empty;
}
