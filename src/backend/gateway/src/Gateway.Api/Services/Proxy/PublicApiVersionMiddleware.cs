using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;
using Gateway.Api.Errors.Proxy;
using Yarp.ReverseProxy.Model;

namespace Gateway.Api.Services.Proxy;

public sealed class PublicApiVersionMiddleware(RequestDelegate next)
{
    public const string VersionItem = "Gateway.ApiVersion";

    public Task InvokeAsync(HttpContext context)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<RouteModel>() is null
            || !PublicApiPath.RequiresApiVersion(context.Request.Path))
        {
            return next(context);
        }

        var header = context.Request.Headers[HeaderNames.ApiVersion].ToString();
        if (string.IsNullOrWhiteSpace(header))
        {
            throw new ApiException(PublicApiVersionErrors.Missing());
        }

        if (!PublicApiPath.TryReadVersion(header, out var version))
        {
            throw new ApiException(PublicApiVersionErrors.Invalid());
        }

        context.Items[VersionItem] = version;
        return next(context);
    }
}
