namespace IdentityServer.Host.Configuration;

public sealed class IdentityAdminOptions
{
    public const string SectionName = "IdentityAdmin";

    public bool Enabled { get; set; }

    public int StepUpMinutes { get; set; } = 10;
}
