using Blogopedia.Contracts.Constants;

namespace IdentityServer.Host.Identity;

public sealed class AuthorApplication
{
    public string ApplicationId { get; set; } = Guid.NewGuid().ToString("N");

    public string UserId { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public string Source { get; set; } = AuthorApplicationSources.Registration;

    public string Motivation { get; set; } = string.Empty;

    public string TopicsJson { get; set; } = "[]";

    public string? PortfolioUrl { get; set; }

    public string Status { get; set; } = AuthorApplicationStatuses.Pending;

    public DateTimeOffset SubmittedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset? DecidedAt { get; set; }

    public string? DecidedBy { get; set; }

    public string? RejectionReason { get; set; }
}
