namespace MediaProcessorWorker.Options;

public sealed class MediaProcessorOptions
{
    public const string SectionName = "MediaProcessor";

    public string MediaServiceBaseUrl { get; set; } = string.Empty;

    public int ThumbnailMaxPixels { get; set; } = 400;

    public int CoverMaxPixels { get; set; } = 1600;

    public int AvatarPixels { get; set; } = 256;

    public int JpegQuality { get; set; } = 85;
}
