namespace Blogopedia.Contracts.Events;

public sealed record MediaProcessed : IBlogopediaEvent
{
    public Guid EventId { get; init; }

    public DateTimeOffset OccurredAt { get; init; }

    public string CorrelationId { get; init; } = string.Empty;

    public string MediaId { get; init; } = string.Empty;

    public string? ThumbnailUrl { get; init; }

    public string? CoverUrl { get; init; }

    public int? Width { get; init; }

    public int? Height { get; init; }
}
