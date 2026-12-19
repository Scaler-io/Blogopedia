namespace Gateway.Api.Contracts.V1.Subscriptions;

public sealed class SubscriptionRequest
{
    public string Name { get; set; } = string.Empty;

    public string? Owner { get; set; }

    public string? ContactEmail { get; set; }

    public string? Description { get; set; }

    public DateTimeOffset? ExpiresAt { get; set; }

    public List<Guid> ApiIds { get; set; } = [];
}
