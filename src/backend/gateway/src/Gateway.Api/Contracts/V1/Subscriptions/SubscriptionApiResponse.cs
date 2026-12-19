namespace Gateway.Api.Contracts.V1.Subscriptions;

public sealed class SubscriptionApiResponse
{
    public Guid ApiId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;
}
