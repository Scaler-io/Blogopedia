namespace Gateway.Api.Data.Entities;

public sealed class GatewaySubscriptionApi
{
    public Guid SubscriptionId { get; set; }

    public GatewaySubscription? Subscription { get; set; }

    public Guid ApiId { get; set; }

    public GatewayApi? Api { get; set; }
}
