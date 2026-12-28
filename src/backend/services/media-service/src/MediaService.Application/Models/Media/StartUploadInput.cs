namespace MediaService.Application.Models.Media;

public sealed class StartUploadInput
{
    public string Kind { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public string OwnerId { get; set; } = string.Empty;

    public string OwnerTenant { get; set; } = string.Empty;
}
