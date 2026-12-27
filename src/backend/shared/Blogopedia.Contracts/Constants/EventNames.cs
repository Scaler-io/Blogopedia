namespace Blogopedia.Contracts.Constants;

public static class EventNames
{
    public const string AccountRegistered = "AccountRegistered";
    public const string AccountEmailConfirmed = "AccountEmailConfirmed";
    public const string AccountRolesChanged = "AccountRolesChanged";
    public const string AccountDeactivated = "AccountDeactivated";
    public const string AccountActivated = "AccountActivated";
    public const string AccountLoggedIn = "AccountLoggedIn";
    public const string UserEmailConfirmationRequested = "UserEmailConfirmationRequested";
    public const string UserPasswordResetRequested = "UserPasswordResetRequested";
    public const string UserTwoFactorCodeIssued = "UserTwoFactorCodeIssued";
    public const string UserSecurityCodeIssued = "UserSecurityCodeIssued";
    public const string UserAccountSecurityChanged = "UserAccountSecurityChanged";
    public const string AuthorApplicationSubmitted = "AuthorApplicationSubmitted";
    public const string AdminTwoFactorCodeIssued = "AdminTwoFactorCodeIssued";
    public const string AdminPasswordResetRequested = "AdminPasswordResetRequested";
    public const string AdminSecurityCodeIssued = "AdminSecurityCodeIssued";
    public const string AdminAccountSecurityChanged = "AdminAccountSecurityChanged";
    public const string IdentityConfigurationChanged = "IdentityConfigurationChanged";

    public const string UserProfileUpserted = "UserProfileUpserted";
    public const string UserDeactivated = "UserDeactivated";

    public const string PostCreated = "PostCreated";
    public const string PostUpdated = "PostUpdated";
    public const string PostSubmitted = "PostSubmitted";
    public const string PostPublished = "PostPublished";
    public const string PostRejected = "PostRejected";
    public const string PostUnpublished = "PostUnpublished";
    public const string PostDeleted = "PostDeleted";
    public const string CategoryChanged = "CategoryChanged";
    public const string TagChanged = "TagChanged";

    public const string MediaUploaded = "MediaUploaded";
    public const string MediaProcessed = "MediaProcessed";
    public const string MediaProcessingFailed = "MediaProcessingFailed";
    public const string MediaDeleted = "MediaDeleted";

    public const string CommentCreated = "CommentCreated";
    public const string CommentUpdated = "CommentUpdated";
    public const string CommentHidden = "CommentHidden";
    public const string CommentDeleted = "CommentDeleted";

    public const string PostLiked = "PostLiked";
    public const string PostUnliked = "PostUnliked";
    public const string PostBookmarked = "PostBookmarked";
    public const string PostViewed = "PostViewed";
    public const string EngagementCountsFlushed = "EngagementCountsFlushed";

    public const string SettingsChanged = "SettingsChanged";
}
