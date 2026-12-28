namespace MediaService.Domain.Enums.Media;

public static class MediaStatus
{
    public const string PendingUpload = "PendingUpload";
    public const string Uploaded = "Uploaded";
    public const string Processing = "Processing";
    public const string Ready = "Ready";
    public const string Failed = "Failed";
}
