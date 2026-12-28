namespace Blogopedia.Contracts.Events;

public sealed record MediaProcessingFailed : IBlogopediaEvent
{
    public Guid EventId { get; init; }

    public DateTimeOffset OccurredAt { get; init; }

    public string CorrelationId { get; init; } = string.Empty;

    public string MediaId { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;
}
