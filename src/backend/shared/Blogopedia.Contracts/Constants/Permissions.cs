namespace Blogopedia.Contracts.Constants;

public static class Permissions
{
    public static class User
    {
        public const string PostReadPublished = "post:read-published";
        public const string PostReadOwn = "post:read-own";
        public const string PostCreate = "post:create";
        public const string PostUpdateOwn = "post:update-own";
        public const string PostDeleteOwnDraft = "post:delete-own-draft";
        public const string PostSubmit = "post:submit";
        public const string MediaUploadOwn = "media:upload-own";
        public const string CommentRead = "comment:read";
        public const string CommentWrite = "comment:write";
        public const string CommentUpdateOwn = "comment:update-own";
        public const string CommentDeleteOwn = "comment:delete-own";
        public const string LikeWrite = "like:write";
        public const string BookmarkWrite = "bookmark:write";
        public const string ProfileReadOwn = "profile:read-own";
        public const string ProfileUpdateOwn = "profile:update-own";
        public const string NotificationReadOwn = "notification:read-own";
    }

    public static class Admin
    {
        public const string PostReadAny = "post:read-any";
        public const string PostUpdateAny = "post:update-any";
        public const string PostReview = "post:review";
        public const string PostPublish = "post:publish";
        public const string PostUnpublish = "post:unpublish";
        public const string PostFeature = "post:feature";
        public const string CategoryManage = "category:manage";
        public const string TagManage = "tag:manage";
        public const string CommentModerate = "comment:moderate";
        public const string MediaManage = "media:manage";
        public const string EngagementReadAdmin = "engagement:read-admin";
        public const string UserList = "user:list";
        public const string UserRead = "user:read";
        public const string StaffList = "staff:list";
        public const string StaffManage = "staff:manage";
        public const string AccountAssignRoles = "account:assign-roles";
        public const string AccountActivate = "account:activate";
        public const string AccountResetPassword = "account:reset-password";
        public const string SettingsRead = "settings:read";
        public const string SettingsUpdate = "settings:update";
        public const string AuditRead = "audit:read";
        public const string ProfileReadOwn = "profile:read-own";
        public const string ProfileUpdateOwn = "profile:update-own";
        public const string NotificationReadOwn = "notification:read-own";
        public const string IdentityConfigRead = "identity-config:read";
        public const string IdentityResourceManage = "identity-resource:manage";
        public const string IdentityClientManage = "identity-client:manage";
        public const string IdentitySecretManage = "identity-secret:manage";
        public const string GatewayConfigRead = "gateway-config:read";
        public const string GatewayApiManage = "gateway-api:manage";
        public const string GatewaySubscriptionManage = "gateway-subscription:manage";
    }
}
