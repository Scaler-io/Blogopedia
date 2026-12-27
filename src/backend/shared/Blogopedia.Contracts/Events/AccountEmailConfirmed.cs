namespace Blogopedia.Contracts.Events;

public sealed record AccountEmailConfirmed : IBlogopediaEvent
{
    public Guid EventId { get; init; }

    public DateTimeOffset OccurredAt { get; init; }

    public string CorrelationId { get; init; } = string.Empty;

    public string UserId { get; init; } = string.Empty;

    public string Tenant { get; init; } = string.Empty;

    public string AccountStatus { get; init; } = string.Empty;
}
