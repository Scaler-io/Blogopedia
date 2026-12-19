namespace Gateway.Api.Configuration;

public sealed class ConfigRefreshOptions
{
    public const string SectionName = "Gateway:ConfigRefresh";

    public int IntervalSeconds { get; set; } = 10;
}
