using Blogopedia.Contracts.Constants;
using Blogopedia.Hosting;
using Duende.IdentityServer.Services;
using IdentityServer.Host.Data;
using IdentityServer.Host.Identity;
using IdentityServer.Host.Seed;
using IdentityServer.Host.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace IdentityServer.Host.Configuration;

public static class IdentityServerServiceCollectionExtensions
{
    public static IServiceCollection AddIdentityPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var stores = ConnectionStringResolver.Resolve(configuration);
        services.AddSingleton(stores);
        services.Configure<IdentityClientOptions>(configuration.GetSection(IdentityClientOptions.SectionName));
        services.Configure<IdentitySeedOptions>(configuration.GetSection(IdentitySeedOptions.SectionName));
        services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<IdentityClientOptions>>().Value);
        services.AddSingleton(sp => sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<IdentitySeedOptions>>().Value);

        services.AddDbContext<AdminIdentityDbContext>(options =>
            options.UseNpgsql(stores.AdminUsers, sql => sql.MigrationsAssembly(typeof(AdminIdentityDbContext).Assembly.FullName)));
        services.AddDbContext<IdentityDataProtectionDbContext>(options =>
            options.UseNpgsql(stores.IdsOperational, sql => sql.MigrationsAssembly(typeof(IdentityDataProtectionDbContext).Assembly.FullName)));

        services.AddIdentity<AdminUser, AdminRole>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireLowercase = true;
                options.Lockout.AllowedForNewUsers = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.SignIn.RequireConfirmedAccount = false;
            })
            .AddEntityFrameworkStores<AdminIdentityDbContext>()
            .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(ConfigureAdminCookie);
        services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme, ConfigureAdminCookie);

        services.AddDataProtection()
            .SetApplicationName("Blogopedia.IdentityServer")
            .PersistKeysToDbContext<IdentityDataProtectionDbContext>();

        services.AddScoped<IdentitySeeder>();
        return services;
    }

    public static IServiceCollection AddIdentityServerServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddIdentityPersistence(configuration);
        var identityAdmin = configuration.GetSection(IdentityAdminOptions.SectionName).Get<IdentityAdminOptions>() ?? new IdentityAdminOptions();
        services.Configure<IdentityAdminOptions>(configuration.GetSection(IdentityAdminOptions.SectionName));
        services.AddAuthorizationBuilder()
            .AddPolicy(AdminAuthorizationPolicies.AdminTenant, policy =>
                policy.RequireAuthenticatedUser()
                    .RequireClaim(ClaimNames.Tenant, Tenants.Admin))
            .AddPolicy(AdminAuthorizationPolicies.IdentityConfigRead, policy =>
                AdminPermissionPolicy(policy, Permissions.Admin.IdentityConfigRead))
            .AddPolicy(AdminAuthorizationPolicies.IdentityResourceManage, policy =>
                AdminPermissionPolicy(policy, Permissions.Admin.IdentityResourceManage))
            .AddPolicy(AdminAuthorizationPolicies.IdentityClientManage, policy =>
                AdminPermissionPolicy(policy, Permissions.Admin.IdentityClientManage))
            .AddPolicy(AdminAuthorizationPolicies.IdentitySecretManage, policy =>
                AdminPermissionPolicy(policy, Permissions.Admin.IdentitySecretManage));
        services.AddScoped<IAuthorizationHandler, AdminPermissionAuthorizationHandler>();
        services.AddRazorPages(options =>
            options.Conventions.Add(new IdentityConsoleRouteConvention(identityAdmin.Enabled)));
        services.AddHttpContextAccessor();

        var stores = ConnectionStringResolver.Resolve(configuration);
        var migrationsAssembly = typeof(AdminIdentityDbContext).Assembly.GetName().Name;

        services.AddIdentityServer(options =>
            {
                options.Events.RaiseErrorEvents = true;
                options.Events.RaiseInformationEvents = true;
                options.Events.RaiseFailureEvents = true;
                options.Events.RaiseSuccessEvents = true;
                options.UserInteraction.LoginUrl = "/Account/Login";
                options.UserInteraction.LogoutUrl = "/admin/account/logout";
                options.UserInteraction.ErrorUrl = "/Home/Error";
                options.UserInteraction.ConsentUrl = "/Consent";
                options.EmitStaticAudienceClaim = true;
                options.Authentication.CookieSameSiteMode = SameSiteMode.Lax;
                options.Authentication.CheckSessionCookieSameSiteMode = SameSiteMode.Lax;
            })
            .AddEntityFrameworkConfigurationStore(options =>
            {
                options.ConfigureDbContext = builder =>
                    builder.UseNpgsql(stores.IdsConfig, sql => sql.MigrationsAssembly(migrationsAssembly));
            })
            .AddEntityFrameworkOperationalStore(options =>
            {
                options.ConfigureDbContext = builder =>
                    builder.UseNpgsql(stores.IdsOperational, sql => sql.MigrationsAssembly(migrationsAssembly));
                options.EnableTokenCleanup = true;
            })
            .AddAspNetIdentity<AdminUser>()
            .AddProfileService<AdminProfileService>()
            .AddTestUsers(TestUsers.Users);

        services.AddBlogopediaRabbitMq(configuration);
        services.AddScoped<AdminProfileService>();
        services.AddScoped<AdminSignInService>();
        services.AddScoped<AdminSecurityCodeService>();
        services.AddScoped<AdminTwoFactorCodeService>();
        services.AddScoped<IdentityConfigStepUpService>();
        services.AddScoped<IdentityConfigurationService>();
        services.AddScoped<IdentityConsoleContext>();
        services.AddScoped<IIdentityEmailEventPublisher, MassTransitIdentityEmailEventPublisher>();
        services.AddSingleton<AdminTwoFactorCodeInbox>();
        services.AddTransient<IProfileService, AdminProfileService>();
        services.PostConfigure<AuthenticationOptions>(options =>
        {
            options.DefaultScheme = IdentityConstants.ApplicationScheme;
            options.DefaultAuthenticateScheme = IdentityConstants.ApplicationScheme;
            options.DefaultSignInScheme = IdentityConstants.ApplicationScheme;
            options.DefaultSignOutScheme = IdentityConstants.ApplicationScheme;
            options.DefaultChallengeScheme = IdentityConstants.ApplicationScheme;
        });
        return services;
    }

    private static void AdminPermissionPolicy(AuthorizationPolicyBuilder policy, string permission) =>
        policy.RequireAuthenticatedUser()
            .RequireClaim(ClaimNames.Tenant, Tenants.Admin)
            .AddRequirements(new AdminPermissionRequirement(permission));

    private static void ConfigureAdminCookie(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = "blogopedia.ids.admin";
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.LoginPath = "/admin/account/login";
        options.LogoutPath = "/admin/account/logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.SlidingExpiration = true;
    }
}
