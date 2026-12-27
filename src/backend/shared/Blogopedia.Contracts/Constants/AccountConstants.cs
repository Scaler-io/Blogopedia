namespace Blogopedia.Contracts.Constants;

public static class AccountStatuses
{
    public const string PendingEmailConfirmation = "PendingEmailConfirmation";
    public const string PendingApproval = "PendingApproval";
    public const string Active = "Active";
    public const string Rejected = "Rejected";
    public const string Deactivated = "Deactivated";
}

public static class AccountTypes
{
    public const string Reader = "Reader";
    public const string Author = "Author";
}

public static class AuthorApplicationStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
}

public static class AuthorApplicationSources
{
    public const string Registration = "Registration";
    public const string Upgrade = "Upgrade";
}
