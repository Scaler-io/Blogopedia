namespace Blogopedia.Contracts.Events;

public sealed record UserEmailConfirmationRequested : IBlogopediaEvent
{
    public Guid EventId { get; init; }

    public DateTimeOffset OccurredAt { get; init; }

    public string CorrelationId { get; init; } = string.Empty;

    public string AccountId { get; init; } = string.Empty;

    public string Tenant { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string ConfirmationUrl { get; init; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; init; }
}
