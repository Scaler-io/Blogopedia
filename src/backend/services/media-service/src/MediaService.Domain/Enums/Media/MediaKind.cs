namespace MediaService.Domain.Enums.Media;

public static class MediaKind
{
    public const string Cover = "Cover";
    public const string Attachment = "Attachment";
    public const string Avatar = "Avatar";

    public static bool IsKnown(string? kind) =>
        kind is Cover or Attachment or Avatar;
}
