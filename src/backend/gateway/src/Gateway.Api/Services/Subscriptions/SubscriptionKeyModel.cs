using Gateway.Api.Data.Entities;

namespace Gateway.Api.Services.Subscriptions;

public sealed class SubscriptionKeyModel
{
    public SubscriptionKeySlot Slot { get; set; }

    public string KeyHint { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}
