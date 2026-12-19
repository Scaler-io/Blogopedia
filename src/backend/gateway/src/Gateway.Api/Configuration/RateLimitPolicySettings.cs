namespace Gateway.Api.Configuration;

public sealed class RateLimitPolicySettings
{
    public int PermitLimit { get; set; } = 100;

    public int WindowSeconds { get; set; } = 60;

    public RateLimitPartitionKey PartitionBy { get; set; } = RateLimitPartitionKey.Subscription;
}
