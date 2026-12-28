namespace Blogopedia.Contracts.Events;

public sealed record MediaUploaded : IBlogopediaEvent
{
    public Guid EventId { get; init; }

    public DateTimeOffset OccurredAt { get; init; }

    public string CorrelationId { get; init; } = string.Empty;

    public string MediaId { get; init; } = string.Empty;

    public string OwnerId { get; init; } = string.Empty;

    public string OwnerTenant { get; init; } = string.Empty;

    public string Kind { get; init; } = string.Empty;

    public string ContentType { get; init; } = string.Empty;
}
