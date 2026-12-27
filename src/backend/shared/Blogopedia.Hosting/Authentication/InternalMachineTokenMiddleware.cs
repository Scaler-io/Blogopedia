using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;

namespace Blogopedia.Hosting;

internal sealed class InternalMachineTokenMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (!ApiRoutes.IsInternalPath(context.Request.Path.Value))
        {
            await next(context);
            return;
        }

        var result = await context.AuthenticateAsync(BlogopediaAuthenticationSchemes.Machine);
        if (!result.Succeeded || result.Principal?.Identity?.IsAuthenticated != true)
        {
            await BlogopediaAuthenticationErrorWriter.WriteAsync(
                context,
                ApiError.Unauthorized(),
                context.RequestAborted);
            return;
        }

        context.User = result.Principal;
        if (result.Principal.FindFirst(ClaimNames.Subject) is not null
            || string.IsNullOrEmpty(result.Principal.FindFirst(ClaimNames.ClientId)?.Value))
        {
            await BlogopediaAuthenticationErrorWriter.WriteAsync(
                context,
                ApiError.Forbidden(),
                context.RequestAborted);
            return;
        }

        await next(context);
    }
}
