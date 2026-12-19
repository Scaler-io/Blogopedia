using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Gateway.Api.Services.Proxy;

namespace Gateway.Api.Configuration;

public static class GatewayPolicyServiceCollectionExtensions
{
    public static IServiceCollection AddGatewayPolicies(this IServiceCollection services, GatewayPolicyOptions policies)
    {
        services.AddCors(options =>
        {
            foreach (var (name, settings) in policies.Cors)
            {
                options.AddPolicy(name, builder => ConfigureCors(builder, settings));
            }
        });

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, cancellationToken) => new ValueTask(GatewayErrorWriter.WriteAsync(
                context.HttpContext,
                StatusCodes.Status429TooManyRequests,
                GatewayErrorWriter.RateLimitedCode,
                "Too many requests. Try again later.",
                cancellationToken));

            foreach (var (name, settings) in policies.RateLimiting)
            {
                options.AddPolicy(name, context => RateLimitPartition.GetFixedWindowLimiter(
                    PartitionKey(context, settings.PartitionBy),
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = settings.PermitLimit,
                        Window = TimeSpan.FromSeconds(settings.WindowSeconds),
                        QueueLimit = 0
                    }));
            }
        });

        services.AddRequestTimeouts(options =>
        {
            foreach (var (name, seconds) in policies.TimeoutSeconds)
            {
                options.AddPolicy(name, TimeSpan.FromSeconds(seconds));
            }
        });

        services.AddOutputCache(options =>
        {
            foreach (var (name, seconds) in policies.OutputCacheSeconds)
            {
                options.AddPolicy(name, builder => builder.Expire(TimeSpan.FromSeconds(seconds)));
            }
        });

        return services;
    }

    private static void ConfigureCors(CorsPolicyBuilder builder, CorsPolicySettings settings)
    {
        builder.WithOrigins(settings.Origins);
        if (settings.Methods.Length == 0)
        {
            builder.AllowAnyMethod();
        }
        else
        {
            builder.WithMethods(settings.Methods);
        }

        if (settings.Headers.Length == 0)
        {
            builder.AllowAnyHeader();
        }
        else
        {
            builder.WithHeaders(settings.Headers);
        }

        if (settings.AllowCredentials)
        {
            builder.AllowCredentials();
        }
    }

    private static string PartitionKey(HttpContext context, RateLimitPartitionKey partitionBy)
    {
        if (partitionBy == RateLimitPartitionKey.Subscription
            && context.Items.TryGetValue(SubscriptionKeyMiddleware.SubscriptionIdItem, out var subscriptionId)
            && subscriptionId is not null)
        {
            return $"subscription:{subscriptionId}";
        }

        return $"ip:{context.Connection.RemoteIpAddress ?? IPAddress.None}";
    }
}
