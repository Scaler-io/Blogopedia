namespace IdentityServer.Host.Services;

/// <summary>Captures Account Center <c>returnUrl</c> before login challenges drop later query values.</summary>
public sealed class AccountReturnMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, AccountReturnService accountReturn)
    {
        if (AccountReturnRules.IsManagePath(context.Request.Path))
        {
            await accountReturn.CaptureAsync(context, context.RequestAborted);
        }

        await next(context);
    }
}
