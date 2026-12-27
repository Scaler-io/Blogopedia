using System.Net.Http.Headers;

namespace Blogopedia.Hosting;

public sealed class BlogopediaMachineTokenHandler(
    IBlogopediaMachineTokenProvider tokenProvider,
    IReadOnlyList<string> scopes) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var token = await tokenProvider.GetAccessTokenAsync(scopes, cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await base.SendAsync(request, cancellationToken);
    }
}
