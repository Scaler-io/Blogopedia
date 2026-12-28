using MediaService.Domain.Enums.Media;

namespace MediaService.Application.Options;

public sealed class MediaLimitOptions
{
    public const string SectionName = "MediaLimits";

    public long CoverMaxBytes { get; set; } = 5 * 1024 * 1024;

    public long AvatarMaxBytes { get; set; } = 2 * 1024 * 1024;

    public long AttachmentMaxBytes { get; set; } = 10 * 1024 * 1024;

    public bool Allows(string kind, long sizeBytes) => sizeBytes > 0 && sizeBytes <= MaxBytes(kind);

    private long MaxBytes(string kind) => kind switch
    {
        MediaKind.Cover => CoverMaxBytes,
        MediaKind.Avatar => AvatarMaxBytes,
        MediaKind.Attachment => AttachmentMaxBytes,
        _ => 0
    };
}
