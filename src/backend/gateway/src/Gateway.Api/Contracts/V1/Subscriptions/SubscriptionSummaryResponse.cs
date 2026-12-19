using Gateway.Api.Data.Entities;

namespace Gateway.Api.Contracts.V1.Subscriptions;

public sealed class SubscriptionSummaryResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Owner { get; set; }

    public SubscriptionStatus Status { get; set; }

    public DateTimeOffset? ExpiresAt { get; set; }

    public int ApiCount { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
