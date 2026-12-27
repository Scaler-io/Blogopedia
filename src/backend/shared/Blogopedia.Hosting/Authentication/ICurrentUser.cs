namespace Blogopedia.Hosting;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    string? Subject { get; }

    string? Tenant { get; }

    string? ClientId { get; }

    IReadOnlyList<string> Roles { get; }

    IReadOnlyList<string> Permissions { get; }

    bool HasPermission(string permission);
}
