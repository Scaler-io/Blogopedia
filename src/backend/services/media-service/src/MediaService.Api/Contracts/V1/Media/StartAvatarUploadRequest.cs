namespace MediaService.Api.Contracts.V1.Media;

public sealed class StartAvatarUploadRequest
{
    public string OwnerId { get; set; } = string.Empty;

    public string OwnerTenant { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }
}
