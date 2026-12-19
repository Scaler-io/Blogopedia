namespace Gateway.Api.Services.Subscriptions;

public sealed class SubscriptionInput
{
    public string Name { get; set; } = string.Empty;

    public string? Owner { get; set; }

    public string? ContactEmail { get; set; }

    public string? Description { get; set; }

    public DateTimeOffset? ExpiresAt { get; set; }

    public List<Guid> ApiIds { get; set; } = [];
}
