namespace Blogopedia.Contracts.Events;

public sealed record AdminSecurityCodeIssued : IBlogopediaEvent
{
    public Guid EventId { get; init; }

    public DateTimeOffset OccurredAt { get; init; }

    public string CorrelationId { get; init; } = string.Empty;

    public string AccountId { get; init; } = string.Empty;

    public string Tenant { get; init; } = string.Empty;

    public string Purpose { get; init; } = string.Empty;

    public string Channel { get; init; } = string.Empty;

    public string? Email { get; init; }

    public string? PhoneNumber { get; init; }

    public string DisplayName { get; init; } = string.Empty;

    public string Code { get; init; } = string.Empty;

    public DateTimeOffset ExpiresAt { get; init; }
}
