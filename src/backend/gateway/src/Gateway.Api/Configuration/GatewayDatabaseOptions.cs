namespace Gateway.Api.Configuration;

public sealed class GatewayDatabaseOptions
{
    public const string SectionName = "Gateway:Database";

    public string Name { get; set; } = "gateway_db";

    public bool MigrateOnStartup { get; set; } = true;
}
