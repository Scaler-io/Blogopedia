namespace MediaService.Application.Models.Media;

public sealed class MediaBlobContent
{
    public required Stream Content { get; init; }

    public required string ContentType { get; init; }

    public required long SizeBytes { get; init; }
}
