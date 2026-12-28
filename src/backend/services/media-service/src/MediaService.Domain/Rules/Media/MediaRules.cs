using MediaService.Domain.Constants.Media;
using MediaService.Domain.Enums.Media;

namespace MediaService.Domain.Rules.Media;

public static class MediaRules
{
    public const int SniffLength = 16;

    private static readonly HashSet<string> ImageTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        MediaContentTypes.Jpeg,
        MediaContentTypes.Png,
        MediaContentTypes.Webp
    };

    public static bool IsAllowedType(string kind, string contentType)
    {
        if (kind is MediaKind.Cover or MediaKind.Avatar)
        {
            return ImageTypes.Contains(contentType);
        }

        return kind == MediaKind.Attachment && (ImageTypes.Contains(contentType) || IsPdf(contentType));
    }

    public static bool IsPdf(string contentType) =>
        contentType.Equals(MediaContentTypes.Pdf, StringComparison.OrdinalIgnoreCase);
}
