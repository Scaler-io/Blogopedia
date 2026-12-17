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
        (Blogopedia.Contracts.Constants.Permissions.Admin.NotificationReadOwn, "notifications", "Staff inbox")
    ];

    public static readonly IReadOnlyList<string> ContentManagerPermissions =
        All.Where(permission => permission.Name is not (
            Blogopedia.Contracts.Constants.Permissions.Admin.StaffList or
            Blogopedia.Contracts.Constants.Permissions.Admin.StaffManage or
            Blogopedia.Contracts.Constants.Permissions.Admin.AccountAssignRoles or
            Blogopedia.Contracts.Constants.Permissions.Admin.AccountActivate or
            Blogopedia.Contracts.Constants.Permissions.Admin.AccountResetPassword or
            Blogopedia.Contracts.Constants.Permissions.Admin.SettingsRead or
            Blogopedia.Contracts.Constants.Permissions.Admin.SettingsUpdate or
            Blogopedia.Contracts.Constants.Permissions.Admin.AuditRead))
            .Select(permission => permission.Name)
            .ToArray();

    public static readonly IReadOnlyList<string> AdminPermissions =
        All.Select(permission => permission.Name).ToArray();
}
