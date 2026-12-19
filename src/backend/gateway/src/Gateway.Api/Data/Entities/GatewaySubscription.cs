namespace Gateway.Api.Data.Entities;

public sealed class GatewaySubscription : IVersionedConfigEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Owner { get; set; }

    public string? ContactEmail { get; set; }

    public string? Description { get; set; }

    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;

    public DateTimeOffset? ExpiresAt { get; set; }

    public long ConfigVersion { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public string CreatedBy { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }

    public string UpdatedBy { get; set; } = string.Empty;

    public List<GatewaySubscriptionApi> Apis { get; set; } = [];

    public List<GatewaySubscriptionKey> Keys { get; set; } = [];
}
