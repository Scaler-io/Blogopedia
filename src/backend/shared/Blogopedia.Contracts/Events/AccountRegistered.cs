namespace Blogopedia.Contracts.Events;

public sealed record AccountRegistered : IBlogopediaEvent
{
    public Guid EventId { get; init; }

    public DateTimeOffset OccurredAt { get; init; }

    public string CorrelationId { get; init; } = string.Empty;

    public string UserId { get; init; } = string.Empty;

    public string Tenant { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string DisplayName { get; init; } = string.Empty;

    public string AccountType { get; init; } = string.Empty;

    public string[] Roles { get; init; } = [];

    public string[] Permissions { get; init; } = [];
}
