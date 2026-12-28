namespace MediaService.Domain.Constants.Media;

public static class MediaBlobNames
{
    public static string Original(Guid mediaId) => $"original/{mediaId:D}";

    public static string Thumbnail(Guid mediaId) => $"thumbnail/{mediaId:D}";

    public static string Cover(Guid mediaId) => $"cover/{mediaId:D}";

    public static string Avatar(Guid mediaId) => $"avatar/{mediaId:D}";
}
