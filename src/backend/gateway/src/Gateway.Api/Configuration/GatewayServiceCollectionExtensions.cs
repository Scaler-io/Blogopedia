using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;
using FluentValidation;
using Gateway.Api.Clients.OpenApi;
using Gateway.Api.Data;
using Gateway.Api.Data.Repositories.Apis;
using Gateway.Api.Data.Repositories.Clusters;
using Gateway.Api.Data.Repositories.Config;
using Gateway.Api.Data.Repositories.Routes;
using Gateway.Api.Data.Repositories.Subscriptions;
using Gateway.Api.Mapping.Apis;
using Gateway.Api.Services.Apis;
using Gateway.Api.Services.Authorization;
using Gateway.Api.Services.Clusters;
using Gateway.Api.Services.Config;
using Gateway.Api.Services.Import;
using Gateway.Api.Services.Proxy;
using Gateway.Api.Services.Routes;
using Gateway.Api.Services.Subscriptions;
using Gateway.Api.Validators.Apis;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Gateway.Api.Configuration;

public static class GatewayServiceCollectionExtensions
{
    public static IServiceCollection AddGatewayServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<GatewayDatabaseOptions>(configuration.GetSection(GatewayDatabaseOptions.SectionName));
        services.Configure<ConfigRefreshOptions>(configuration.GetSection(ConfigRefreshOptions.SectionName));
        services.Configure<OpenApiImportOptions>(configuration.GetSection(OpenApiImportOptions.SectionName));
        services.Configure<GatewayPolicyOptions>(configuration.GetSection(GatewayPolicyOptions.SectionName));
        services.Configure<JsonOptions>(options => GatewayJson.Apply(options.JsonSerializerOptions));
        services.ConfigureHttpJsonOptions(options => GatewayJson.Apply(options.SerializerOptions));

        services.TryAddSingleton(TimeProvider.System);
        services.AddGatewayAuthentication(configuration);
        services.AddGatewayPolicies(configuration.GetSection(GatewayPolicyOptions.SectionName).Get<GatewayPolicyOptions>() ?? new GatewayPolicyOptions());
        services.AddGatewayPersistence(configuration);
        services.AddGatewayProxy();
        services.AddGatewayManagement(configuration);
        return services;
    }

    private static void AddGatewayManagement(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<IApiService, ApiService>();
        services.AddScoped<IRouteService, RouteService>();
        services.AddScoped<IClusterService, ClusterService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<IImportService, ImportService>();
        services.AddScoped<IGatewayConfigService, GatewayConfigService>();
        services.AddValidatorsFromAssemblyContaining<ApiInputValidator>();
        services.AddAutoMapper(
            config => config.LicenseKey = configuration["AutoMapper:LicenseKey"],
            typeof(ApisProfile).Assembly);

        var import = configuration.GetSection(OpenApiImportOptions.SectionName).Get<OpenApiImportOptions>() ?? new OpenApiImportOptions();
        services
            .AddHttpClient<IOpenApiDocumentClient, OpenApiDocumentClient>(client =>
                client.Timeout = TimeSpan.FromSeconds(Math.Max(1, import.TimeoutSeconds)))
            .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { AllowAutoRedirect = false });
    }

    private static void AddGatewayAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var authentication = configuration.GetSection(GatewayAuthenticationOptions.SectionName).Get<GatewayAuthenticationOptions>()
            ?? new GatewayAuthenticationOptions();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = authentication.Authority;
                options.Audience = authentication.Audience;
                options.RequireHttpsMetadata = authentication.RequireHttpsMetadata;
                options.MapInboundClaims = false;
                options.TokenValidationParameters.NameClaimType = ClaimNames.Name;
                options.TokenValidationParameters.RoleClaimType = ClaimNames.Role;
                if (authentication.ValidIssuers.Length > 0)
                {
                    options.TokenValidationParameters.ValidIssuers = authentication.ValidIssuers;
                }

                options.Events = new JwtBearerEvents
                {
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        await GatewayErrorWriter.WriteAsync(
                            context.HttpContext,
                            StatusCodes.Status401Unauthorized,
                            ErrorCodes.Unauthorized,
                            "Authentication is required.",
                            context.HttpContext.RequestAborted);
                    },
                    OnForbidden = context => GatewayErrorWriter.WriteAsync(
                        context.HttpContext,
                        StatusCodes.Status403Forbidden,
                        ErrorCodes.Forbidden,
                        "The caller is not allowed to perform this action.",
                        context.HttpContext.RequestAborted)
                };
            });

        services.AddSingleton<IAuthorizationPolicyProvider, GatewayAuthorizationPolicyProvider>();
        services.AddScoped<ICurrentActor, HttpCurrentActor>();
    }

    private static void AddGatewayPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = GatewayConnectionStringResolver.Resolve(configuration);
        services.AddDbContext<GatewayDbContext>(options => options.UseNpgsql(connectionString));
        services.AddHostedService<GatewayDatabaseMigrator>();

        services.AddScoped<IGatewayApiRepository, GatewayApiRepository>();
        services.AddScoped<IGatewayClusterRepository, GatewayClusterRepository>();
        services.AddScoped<IGatewayRouteRepository, GatewayRouteRepository>();
        services.AddScoped<IGatewaySubscriptionRepository, GatewaySubscriptionRepository>();
        services.AddScoped<IGatewayConfigRepository, GatewayConfigRepository>();
    }

    private static void AddGatewayProxy(this IServiceCollection services)
    {
        services
            .AddReverseProxy()
            .LoadFromMemory([], [])
            .AddTransforms<GatewayTransformProvider>();

        services.AddSingleton<SubscriptionKeyStore>();
        services.AddSingleton<GatewayRuntimeState>();
        services.AddSingleton<IProxyConfigValidator, ProxyConfigValidator>();
        services.AddSingleton<GatewayConfigRefreshService>();
        services.AddSingleton<IGatewayConfigRefresher>(provider => provider.GetRequiredService<GatewayConfigRefreshService>());
        services.AddHostedService(provider => provider.GetRequiredService<GatewayConfigRefreshService>());
    }
}
