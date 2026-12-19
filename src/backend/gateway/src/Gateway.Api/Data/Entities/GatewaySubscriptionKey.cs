namespace Gateway.Api.Data.Entities;

public sealed class GatewaySubscriptionKey
{
    public Guid Id { get; set; }

    public Guid SubscriptionId { get; set; }

    public SubscriptionKeySlot Slot { get; set; }

    public string KeyHash { get; set; } = string.Empty;

    public string KeyHint { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }
}
