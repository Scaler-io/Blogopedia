namespace IdentityServer.Host.Services;

/// <summary>Captures Account Center and User web return values before later Identity navigation drops them.</summary>
public sealed class AccountReturnMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context,
        AccountReturnService accountReturn,
        UserAuthReturnService userAuthReturn)
    {
        if (AccountReturnRules.IsManagePath(context.Request.Path))
        {
            await accountReturn.CaptureAsync(context, context.RequestAborted);
        }

        if (UserAuthReturnRules.IsUserAccountPath(context.Request.Path))
        {
            await userAuthReturn.CaptureAsync(context, context.RequestAborted);
        }

        await next(context);
    }
}
