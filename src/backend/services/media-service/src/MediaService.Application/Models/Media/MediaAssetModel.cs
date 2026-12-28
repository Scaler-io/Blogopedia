namespace MediaService.Application.Models.Media;

public sealed class MediaAssetModel
{
    public string MediaId { get; set; } = string.Empty;

    public string OwnerId { get; set; } = string.Empty;

    public string OwnerTenant { get; set; } = string.Empty;

    public string Kind { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public string Status { get; set; } = string.Empty;

    public string OriginalUrl { get; set; } = string.Empty;

    public string? ThumbnailUrl { get; set; }

    public string? CoverUrl { get; set; }

    public int? Width { get; set; }

    public int? Height { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ProcessedAt { get; set; }

    public string? FailureReason { get; set; }
}
