namespace MediaProcessorWorker.Models.Media;

public sealed class ImageDerivatives
{
    public required byte[] Thumbnail { get; init; }

    public byte[]? Cover { get; init; }

    public byte[]? Avatar { get; init; }

    public required int Width { get; init; }

    public required int Height { get; init; }

    public required string ContentType { get; init; }
}
