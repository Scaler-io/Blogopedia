using Blogopedia.Contracts.Constants;

namespace IdentityServer.Host.Seed;

public static class AdminPermissionCatalog
{
    public static readonly IReadOnlyList<(string Name, string Category, string Description)> All =
    [
        (Blogopedia.Contracts.Constants.Permissions.Admin.PostReadAny, "posts", "List and open any post, including the review queue"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.PostUpdateAny, "posts", "Manager edit of content fields"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.PostReview, "posts", "Open review, approve, reject"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.PostPublish, "posts", "Publish or republish"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.PostUnpublish, "posts", "Unpublish"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.PostFeature, "posts", "Set featured flag"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.CategoryManage, "taxonomy", "Create, update, activate categories"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.TagManage, "taxonomy", "Create and update tags"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.CommentModerate, "comments", "List, hide, restore comments"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.MediaManage, "media", "Admin media list and manager delete"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.EngagementReadAdmin, "engagement", "Raw engagement counts"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.UserList, "users", "List and view user-tenant accounts"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.UserRead, "users", "Read one user-tenant account"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.StaffList, "staff", "List and view admin-tenant staff"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.StaffManage, "staff", "Create staff accounts"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.AccountAssignRoles, "accounts", "Grant or revoke roles in either tenant"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.AccountActivate, "accounts", "Activate or deactivate accounts in either tenant"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.AccountResetPassword, "accounts", "ADMIN password reset"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.SettingsRead, "settings", "Read admin settings"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.SettingsUpdate, "settings", "Write settings, featured posts, maintenance"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.AuditRead, "audit", "Query audit records"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.ProfileReadOwn, "profile", "Read staff profile"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.ProfileUpdateOwn, "profile", "Update staff profile"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.NotificationReadOwn, "notifications", "Staff inbox"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.IdentityConfigRead, "identity", "Read Identity Server clients, API resources, API scopes, and identity resources"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.IdentityResourceManage, "identity", "Create, update, and delete API scopes, API resources, and identity resources"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.IdentityClientManage, "identity", "Create, update, and delete clients, grants, scopes, and redirect URIs"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.IdentitySecretManage, "identity", "Generate and revoke client secrets"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.GatewayConfigRead, "gateway", "Read Gateway APIs, routes, clusters, subscriptions, and live config"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.GatewayApiManage, "gateway", "Onboard, edit, publish, and disable Gateway APIs, routes, and clusters"),
        (Blogopedia.Contracts.Constants.Permissions.Admin.GatewaySubscriptionManage, "gateway", "Create subscriptions, assign APIs, and issue or revoke subscription keys")
    ];

    public static readonly IReadOnlyList<string> IdentityConsolePermissions =
    [
        Blogopedia.Contracts.Constants.Permissions.Admin.IdentityConfigRead,
        Blogopedia.Contracts.Constants.Permissions.Admin.IdentityResourceManage,
        Blogopedia.Contracts.Constants.Permissions.Admin.IdentityClientManage,
        Blogopedia.Contracts.Constants.Permissions.Admin.IdentitySecretManage
    ];

    public static readonly IReadOnlyList<string> GatewayConsolePermissions =
    [
        Blogopedia.Contracts.Constants.Permissions.Admin.GatewayConfigRead,
        Blogopedia.Contracts.Constants.Permissions.Admin.GatewayApiManage,
        Blogopedia.Contracts.Constants.Permissions.Admin.GatewaySubscriptionManage
    ];

    public static readonly IReadOnlyList<string> AdminPermissions =
        All.Select(permission => permission.Name)
            .Where(name => !IdentityConsolePermissions.Contains(name) && !GatewayConsolePermissions.Contains(name))
            .ToArray();

    public static readonly IReadOnlyList<string> ContentManagerPermissions =
        AdminPermissions.Where(name => name is not (
            Blogopedia.Contracts.Constants.Permissions.Admin.StaffList or
            Blogopedia.Contracts.Constants.Permissions.Admin.StaffManage or
            Blogopedia.Contracts.Constants.Permissions.Admin.AccountAssignRoles or
            Blogopedia.Contracts.Constants.Permissions.Admin.AccountActivate or
            Blogopedia.Contracts.Constants.Permissions.Admin.AccountResetPassword or
            Blogopedia.Contracts.Constants.Permissions.Admin.SettingsRead or
            Blogopedia.Contracts.Constants.Permissions.Admin.SettingsUpdate or
            Blogopedia.Contracts.Constants.Permissions.Admin.AuditRead))
            .ToArray();

    public static readonly IReadOnlyList<string> IdentityAdminPermissions =
    [
        .. IdentityConsolePermissions,
        Blogopedia.Contracts.Constants.Permissions.Admin.ProfileReadOwn,
        Blogopedia.Contracts.Constants.Permissions.Admin.ProfileUpdateOwn,
        Blogopedia.Contracts.Constants.Permissions.Admin.NotificationReadOwn
    ];

    public static readonly IReadOnlyList<string> GatewayAdminPermissions =
    [
        .. GatewayConsolePermissions,
        Blogopedia.Contracts.Constants.Permissions.Admin.ProfileReadOwn,
        Blogopedia.Contracts.Constants.Permissions.Admin.ProfileUpdateOwn,
        Blogopedia.Contracts.Constants.Permissions.Admin.NotificationReadOwn
    ];
}
