namespace Blogopedia.Contracts.Events;

public sealed record IdentityConfigurationChanged : IBlogopediaEvent
{
    public Guid EventId { get; init; }

    public DateTimeOffset OccurredAt { get; init; }

    public string CorrelationId { get; init; } = string.Empty;

    public string AccountId { get; init; } = string.Empty;

    public string Tenant { get; init; } = string.Empty;

    public string EntityType { get; init; } = string.Empty;

    public string EntityKey { get; init; } = string.Empty;

    public string Action { get; init; } = string.Empty;
}
