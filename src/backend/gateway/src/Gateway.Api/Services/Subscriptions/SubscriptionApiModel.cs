namespace Gateway.Api.Services.Subscriptions;

public sealed class SubscriptionApiModel
{
    public Guid ApiId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Slug { get; set; } = string.Empty;
}
