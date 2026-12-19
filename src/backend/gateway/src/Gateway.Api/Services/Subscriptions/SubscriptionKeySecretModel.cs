using Gateway.Api.Data.Entities;

namespace Gateway.Api.Services.Subscriptions;

public sealed class SubscriptionKeySecretModel
{
    public Guid SubscriptionId { get; set; }

    public SubscriptionKeySlot Slot { get; set; }

    public string Key { get; set; } = string.Empty;

    public string KeyHint { get; set; } = string.Empty;
}
