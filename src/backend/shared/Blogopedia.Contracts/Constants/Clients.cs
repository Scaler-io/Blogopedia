namespace Blogopedia.Contracts.Constants;

public static class Clients
{
    public const string AdminSpa = "blogopedia-admin-spa";
    public const string UserSpa = "blogopedia-user-spa";
    public const string UserWeb = "blogopedia-user-web";
    public const string Mobile = "blogopedia-mobile";
    public const string GatewaySpa = "blogopedia-gateway-spa";

    public const string IdentityServer = "svc-identity-server";
    public const string IdentityProfile = "svc-identity-profile";
    public const string Content = "svc-content";
    public const string Media = "svc-media";
    public const string Comments = "svc-comments";
    public const string Engagement = "svc-engagement";
    public const string Search = "svc-search";
    public const string Notifications = "svc-notifications";
    public const string Settings = "svc-settings";
    public const string Audit = "svc-audit";

    public const string SearchIndexer = "worker-search-indexer";
    public const string NotificationDispatcher = "worker-notification-dispatcher";
    public const string MediaProcessor = "worker-media-processor";
    public const string EngagementAggregator = "worker-engagement-aggregator";
    public const string AuditProjector = "worker-audit-projector";
}
