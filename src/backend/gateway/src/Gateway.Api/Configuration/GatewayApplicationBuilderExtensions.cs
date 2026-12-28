using Gateway.Api.Services.Proxy;

namespace Gateway.Api.Configuration;

public static class GatewayApplicationBuilderExtensions
{
    public static IApplicationBuilder UseGatewayPipeline(this IApplicationBuilder app)
    {
        app.UseRouting();
        app.UseCors();
        app.UseAuthentication();
        app.UseMiddleware<PublicApiVersionMiddleware>();
        app.UseMiddleware<SubscriptionKeyMiddleware>();
        return app;
    }

    public static WebApplication MapGatewayEndpoints(this WebApplication app)
    {
        app.UseRateLimiter();
        app.UseRequestTimeouts();
        app.UseOutputCache();
        app.MapReverseProxy();
        return app;
    }
}
