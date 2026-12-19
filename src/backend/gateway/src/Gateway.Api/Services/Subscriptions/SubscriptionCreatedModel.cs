namespace Gateway.Api.Services.Subscriptions;

public sealed class SubscriptionCreatedModel
{
    public SubscriptionModel Subscription { get; set; } = new();

    public string PrimaryKey { get; set; } = string.Empty;

    public string SecondaryKey { get; set; } = string.Empty;
}
