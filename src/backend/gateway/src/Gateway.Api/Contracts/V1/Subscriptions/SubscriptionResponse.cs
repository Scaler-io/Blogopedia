using Gateway.Api.Data.Entities;

namespace Gateway.Api.Contracts.V1.Subscriptions;

public sealed class SubscriptionResponse
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Owner { get; set; }

    public string? ContactEmail { get; set; }

    public string? Description { get; set; }

    public SubscriptionStatus Status { get; set; }

    public DateTimeOffset? ExpiresAt { get; set; }

    public List<SubscriptionApiResponse> Apis { get; set; } = [];

    public List<SubscriptionKeyResponse> Keys { get; set; } = [];

    public long ConfigVersion { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    public string UpdatedBy { get; set; } = string.Empty;
}
