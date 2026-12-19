using Gateway.Api.Data.Entities;

namespace Gateway.Api.Contracts.V1.Subscriptions;

public sealed class SubscriptionKeySecretResponse
{
    public Guid SubscriptionId { get; set; }

    public SubscriptionKeySlot Slot { get; set; }

    public string Key { get; set; } = string.Empty;

    public string KeyHint { get; set; } = string.Empty;
}
