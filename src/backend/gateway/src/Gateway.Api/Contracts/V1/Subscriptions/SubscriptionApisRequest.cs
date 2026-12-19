namespace Gateway.Api.Contracts.V1.Subscriptions;

public sealed class SubscriptionApisRequest
{
    public List<Guid> ApiIds { get; set; } = [];
}
