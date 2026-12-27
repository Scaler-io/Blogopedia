namespace Blogopedia.Contracts.Events;

public sealed record AuthorApplicationSubmitted : IBlogopediaEvent
{
    public Guid EventId { get; init; }

    public DateTimeOffset OccurredAt { get; init; }

    public string CorrelationId { get; init; } = string.Empty;

    public string ApplicationId { get; init; } = string.Empty;

    public string UserId { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string Source { get; init; } = string.Empty;

    public DateTimeOffset SubmittedAt { get; init; }
}
