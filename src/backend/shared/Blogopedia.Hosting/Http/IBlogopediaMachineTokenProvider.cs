namespace Blogopedia.Hosting;

public interface IBlogopediaMachineTokenProvider
{
    Task<string> GetAccessTokenAsync(IReadOnlyList<string> scopes, CancellationToken cancellationToken = default);
}
