using Gateway.Api.Data.Entities;

namespace Gateway.Api.Services.Subscriptions;

public sealed record SubscriptionKeyEntry(
    Guid SubscriptionId,
    SubscriptionStatus Status,
    DateTimeOffset? ExpiresAt,
    IReadOnlySet<Guid> ApiIds);
