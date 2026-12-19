namespace Gateway.Api.Contracts.V1.Subscriptions;

public sealed class SubscriptionCreatedResponse
{
    public SubscriptionResponse Subscription { get; set; } = new();

    public string PrimaryKey { get; set; } = string.Empty;

    public string SecondaryKey { get; set; } = string.Empty;
}
