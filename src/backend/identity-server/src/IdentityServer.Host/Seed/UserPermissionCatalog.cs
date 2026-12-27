using Blogopedia.Contracts.Constants;

namespace IdentityServer.Host.Seed;

public static class UserPermissionCatalog
{
    public static readonly IReadOnlyList<(string Name, string Category, string Description)> All =
    [
        (Permissions.User.PostReadPublished, "posts", "Read published posts, categories, tags, and search"),
        (Permissions.User.PostReadOwn, "posts", "Read own posts in any status"),
        (Permissions.User.PostCreate, "posts", "Create a draft"),
        (Permissions.User.PostUpdateOwn, "posts", "Edit own draft, rejected, or unpublished post"),
        (Permissions.User.PostDeleteOwnDraft, "posts", "Delete own draft"),
        (Permissions.User.PostSubmit, "posts", "Submit or resubmit own post"),
        (Permissions.User.MediaUploadOwn, "media", "Upload own cover, attachment, or avatar"),
        (Permissions.User.CommentRead, "comments", "Read comment threads"),
        (Permissions.User.CommentWrite, "comments", "Create a comment on a published post"),
        (Permissions.User.CommentUpdateOwn, "comments", "Edit own comment"),
        (Permissions.User.CommentDeleteOwn, "comments", "Delete own comment"),
        (Permissions.User.LikeWrite, "engagement", "Like or unlike a post"),
        (Permissions.User.BookmarkWrite, "engagement", "Bookmark or unbookmark a post"),
        (Permissions.User.ProfileReadOwn, "profile", "Read own profile"),
        (Permissions.User.ProfileUpdateOwn, "profile", "Update own profile"),
        (Permissions.User.NotificationReadOwn, "notifications", "Read own inbox")
    ];

    public static readonly IReadOnlyList<string> UserPermissions =
    [
        Permissions.User.PostReadPublished,
        Permissions.User.CommentRead,
        Permissions.User.CommentWrite,
        Permissions.User.CommentUpdateOwn,
        Permissions.User.CommentDeleteOwn,
        Permissions.User.LikeWrite,
        Permissions.User.BookmarkWrite,
        Permissions.User.ProfileReadOwn,
        Permissions.User.ProfileUpdateOwn,
        Permissions.User.NotificationReadOwn,
        Permissions.User.MediaUploadOwn
    ];

    public static readonly IReadOnlyList<string> ContentCreatorPermissions =
    [
        .. UserPermissions,
        Permissions.User.PostReadOwn,
        Permissions.User.PostCreate,
        Permissions.User.PostUpdateOwn,
        Permissions.User.PostDeleteOwnDraft,
        Permissions.User.PostSubmit
    ];
}
