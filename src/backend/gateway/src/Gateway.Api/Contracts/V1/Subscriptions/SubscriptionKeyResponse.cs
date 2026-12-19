using Gateway.Api.Data.Entities;

namespace Gateway.Api.Contracts.V1.Subscriptions;

public sealed class SubscriptionKeyResponse
{
    public SubscriptionKeySlot Slot { get; set; }

    public string KeyHint { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}
