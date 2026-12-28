using System.Net.Http.Headers;
using System.Security.Claims;
using Blogopedia.Contracts.Constants;
using Yarp.ReverseProxy.Transforms;
using Yarp.ReverseProxy.Transforms.Builder;

namespace Gateway.Api.Services.Proxy;

public sealed class GatewayTransformProvider : ITransformProvider
{
    private static readonly string[] StrippedHeaders =
    [
        HeaderNames.SubscriptionKey,
        HeaderNames.SubscriptionId,
        HeaderNames.UserId,
        HeaderNames.Tenant,
        HeaderNames.Email,
        HeaderNames.DisplayName,
        HeaderNames.Roles,
        HeaderNames.Permissions,
        HeaderNames.ClientId
    ];

    public void ValidateRoute(TransformRouteValidationContext context)
    {
    }

    public void ValidateCluster(TransformClusterValidationContext context)
    {
    }

    public void Apply(TransformBuilderContext context) => context.AddRequestTransform(transformContext =>
    {
        foreach (var header in StrippedHeaders)
        {
            RequestTransform.RemoveHeader(transformContext, header);
        }

        var headers = transformContext.ProxyRequest.Headers;
        if (transformContext.HttpContext.Items.TryGetValue(SubscriptionKeyMiddleware.SubscriptionIdItem, out var subscriptionId))
        {
            headers.TryAddWithoutValidation(HeaderNames.SubscriptionId, subscriptionId?.ToString());
        }

        AddIdentityHeaders(transformContext.HttpContext.User, headers);
        RewriteVersionedPublicPath(transformContext);
        return ValueTask.CompletedTask;
    });

    private static void RewriteVersionedPublicPath(RequestTransformContext transformContext)
    {
        var publicPath = transformContext.HttpContext.Request.Path;
        if (!PublicApiPath.RequiresApiVersion(publicPath))
        {
            return;
        }

        var version = transformContext.HttpContext.Items[PublicApiVersionMiddleware.VersionItem] as string;
        if (string.IsNullOrEmpty(version)
            && !PublicApiPath.TryReadVersion(transformContext.HttpContext.Request.Headers[HeaderNames.ApiVersion].ToString(), out version))
        {
            return;
        }

        transformContext.Path = PublicApiPath.ToDestinationPath(publicPath, version);
        RequestTransform.RemoveHeader(transformContext, HeaderNames.ApiVersion);
    }

    private static void AddIdentityHeaders(ClaimsPrincipal user, HttpRequestHeaders headers)
    {
        var subject = user.FindFirst(ClaimNames.Subject)?.Value;
        if (user.Identity?.IsAuthenticated != true || string.IsNullOrEmpty(subject))
        {
            return;
        }

        headers.TryAddWithoutValidation(HeaderNames.UserId, subject);
        AddIfPresent(headers, HeaderNames.Tenant, user.FindFirst(ClaimNames.Tenant)?.Value);
        AddIfPresent(headers, HeaderNames.Email, user.FindFirst(ClaimNames.Email)?.Value);
        AddIfPresent(headers, HeaderNames.DisplayName, EscapeOrNull(user.FindFirst(ClaimNames.Name)?.Value));
        AddIfPresent(headers, HeaderNames.Roles, JoinClaims(user, ClaimNames.Role));
        AddIfPresent(headers, HeaderNames.Permissions, JoinClaims(user, ClaimNames.Permission));
        AddIfPresent(headers, HeaderNames.ClientId, user.FindFirst(ClaimNames.ClientId)?.Value);
    }

    private static void AddIfPresent(HttpRequestHeaders headers, string name, string? value)
    {
        if (!string.IsNullOrEmpty(value))
        {
            headers.TryAddWithoutValidation(name, value);
        }
    }

    private static string? EscapeOrNull(string? value) => value is null ? null : Uri.EscapeDataString(value);

    private static string? JoinClaims(ClaimsPrincipal user, string type)
    {
        var values = user.FindAll(type).Select(claim => claim.Value).ToArray();
        return values.Length == 0 ? null : string.Join(',', values);
    }
}
