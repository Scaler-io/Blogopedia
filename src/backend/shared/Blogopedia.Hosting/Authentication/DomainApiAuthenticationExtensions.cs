using Blogopedia.Contracts.Constants;
using Blogopedia.Contracts.Http;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Blogopedia.Hosting;

public static class DomainApiAuthenticationExtensions
{
    public static IServiceCollection AddBlogopediaDomainApiAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var authentication = configuration.GetSection(BlogopediaAuthenticationOptions.SectionName)
            .Get<BlogopediaAuthenticationOptions>()
            ?? new BlogopediaAuthenticationOptions();

        services.AddSingleton(authentication);
        services.TryAddSingleton<BlogopediaDomainApiAuthenticationMarker>();

        services
            .AddAuthentication(options =>
            {
                options.DefaultScheme = BlogopediaAuthenticationSchemes.Selector;
                options.DefaultAuthenticateScheme = BlogopediaAuthenticationSchemes.Selector;
                options.DefaultChallengeScheme = BlogopediaAuthenticationSchemes.Selector;
            })
            .AddPolicyScheme(BlogopediaAuthenticationSchemes.Selector, BlogopediaAuthenticationSchemes.Selector, options =>
            {
                options.ForwardDefaultSelector = context =>
                    ApiRoutes.IsInternalPath(context.Request.Path.Value)
                        ? BlogopediaAuthenticationSchemes.Machine
                        : BlogopediaAuthenticationSchemes.User;
            })
            .AddJwtBearer(BlogopediaAuthenticationSchemes.User, options =>
                ConfigureJwt(options, authentication, authentication.Audience))
            .AddJwtBearer(BlogopediaAuthenticationSchemes.Machine, options =>
                ConfigureJwt(options, authentication, authentication.InternalAudience));

        services.AddSingleton<IAuthorizationPolicyProvider, DomainApiAuthorizationPolicyProvider>();
        services.AddSingleton<IAuthorizationHandler, ScopeAuthorizationHandler>();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        return services;
    }

    private static void ConfigureJwt(JwtBearerOptions options, BlogopediaAuthenticationOptions authentication, string audience)
    {
        options.Authority = authentication.Authority;
        options.Audience = audience;
        options.RequireHttpsMetadata = authentication.RequireHttpsMetadata;
        options.MapInboundClaims = false;
        options.TokenValidationParameters.NameClaimType = ClaimNames.Name;
        options.TokenValidationParameters.RoleClaimType = ClaimNames.Role;
        options.TokenValidationParameters.ValidAudience = audience;
        if (authentication.ValidIssuers.Length > 0)
        {
            options.TokenValidationParameters.ValidIssuers = authentication.ValidIssuers;
        }

        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                await BlogopediaAuthenticationErrorWriter.WriteAsync(
                    context.HttpContext,
                    ApiError.Unauthorized(),
                    context.HttpContext.RequestAborted);
            },
            OnForbidden = context => BlogopediaAuthenticationErrorWriter.WriteAsync(
                context.HttpContext,
                ApiError.Forbidden(),
                context.HttpContext.RequestAborted)
        };
    }
}
