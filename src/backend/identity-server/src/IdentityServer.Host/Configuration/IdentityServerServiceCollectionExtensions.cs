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
        services.AddDbContext<UserIdentityDbContext>(options =>
            options.UseNpgsql(stores.UserUsers, sql => sql.MigrationsAssembly(typeof(UserIdentityDbContext).Assembly.FullName)));
        services.AddDbContext<IdentityDataProtectionDbContext>(options =>
            options.UseNpgsql(stores.IdsOperational, sql => sql.MigrationsAssembly(typeof(IdentityDataProtectionDbContext).Assembly.FullName)));

        services.AddIdentity<AdminUser, AdminRole>(ConfigureIdentityOptions)
            .AddEntityFrameworkStores<AdminIdentityDbContext>()
            .AddDefaultTokenProviders();

        services.AddIdentityCore<UserUser>(ConfigureIdentityOptions)
            .AddRoles<UserRole>()
            .AddEntityFrameworkStores<UserIdentityDbContext>()
            .AddDefaultTokenProviders()
            .AddSignInManager();

        services.Configure<DataProtectionTokenProviderOptions>(options =>
            options.TokenLifespan = TimeSpan.FromHours(24));

        services.ConfigureApplicationCookie(ConfigureAdminCookie);
        services.PostConfigure<CookieAuthenticationOptions>(IdentityConstants.ApplicationScheme, ConfigureAdminCookie);
        services.AddAuthentication()
            .AddCookie(IdentityAuthenticationSchemes.User, ConfigureUserCookie)
            .AddCookie(IdentityAuthenticationSchemes.UserTwoFactor, ConfigureUserTwoFactorCookie)
            .AddPolicyScheme(IdentityAuthenticationSchemes.Selector, "Blogopedia Identity", options =>
            {
                options.ForwardDefaultSelector = SelectAuthenticationScheme;
            });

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
            .AddPolicy(UserAuthorizationPolicies.UserTenant, policy =>
                policy.AddAuthenticationSchemes(IdentityAuthenticationSchemes.User)
                    .RequireAuthenticatedUser()
                    .RequireClaim(ClaimNames.Tenant, Tenants.User))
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
                options.UserInteraction.LoginReturnUrlParameter = "returnUrl";
                options.UserInteraction.LogoutUrl = "/Account/Logout";
                options.UserInteraction.LogoutIdParameter = "logoutId";
                options.UserInteraction.ErrorUrl = "/Home/Error";
                options.UserInteraction.ErrorIdParameter = "errorId";
                options.UserInteraction.ConsentUrl = "/Consent";
                options.UserInteraction.ConsentReturnUrlParameter = "returnUrl";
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
            .AddProfileService<TenantProfileService>()
            .AddTestUsers(TestUsers.Users);

        services.AddBlogopediaRabbitMq(configuration);
        services.AddScoped<AdminProfileService>();
        services.AddScoped<UserProfileService>();
        services.AddScoped<AdminSignInService>();
        services.AddScoped<UserSignInService>();
        services.AddScoped<UserAccountService>();
        services.AddScoped<AdminSecurityCodeService>();
        services.AddScoped<AdminTwoFactorCodeService>();
        services.AddScoped<UserSecurityCodeService>();
        services.AddScoped<UserTwoFactorCodeService>();
        services.AddScoped<IdentityConfigStepUpService>();
        services.AddScoped<IdentityConfigurationService>();
        services.AddScoped<IdentityConsoleContext>();
        services.AddScoped<AccountReturnService>();
        services.AddScoped<UserAuthReturnService>();
        services.AddScoped<IIdentityEmailEventPublisher, MassTransitIdentityEmailEventPublisher>();
        services.AddSingleton<AdminTwoFactorCodeInbox>();
        services.AddSingleton<UserTwoFactorCodeInbox>();
        services.AddSingleton<ClientTenantResolver>();
        services.AddTransient<IProfileService, TenantProfileService>();
        services.PostConfigure<AuthenticationOptions>(options =>
        {
            options.DefaultScheme = IdentityAuthenticationSchemes.Selector;
            options.DefaultAuthenticateScheme = IdentityAuthenticationSchemes.Selector;
            options.DefaultSignInScheme = IdentityConstants.ApplicationScheme;
            options.DefaultSignOutScheme = IdentityAuthenticationSchemes.Selector;
            options.DefaultChallengeScheme = IdentityAuthenticationSchemes.Selector;
        });
        return services;
    }

    private static void AdminPermissionPolicy(AuthorizationPolicyBuilder policy, string permission) =>
        policy.RequireAuthenticatedUser()
            .RequireClaim(ClaimNames.Tenant, Tenants.Admin)
            .AddRequirements(new AdminPermissionRequirement(permission));

    private static void ConfigureIdentityOptions(IdentityOptions options)
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.SignIn.RequireConfirmedAccount = false;
    }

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

    private static void ConfigureUserCookie(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = IdentityAuthenticationSchemes.UserCookieName;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.LoginPath = "/user/account/login";
        options.LogoutPath = "/user/account/logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.SlidingExpiration = true;
    }

    private static void ConfigureUserTwoFactorCookie(CookieAuthenticationOptions options)
    {
        options.Cookie.Name = IdentityAuthenticationSchemes.UserTwoFactorCookieName;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
        options.SlidingExpiration = false;
    }

    private static string SelectAuthenticationScheme(HttpContext context)
    {
        var path = context.Request.Path;
        if (path.StartsWithSegments("/user"))
        {
            return IdentityAuthenticationSchemes.User;
        }

        if (path.StartsWithSegments("/admin"))
        {
            return IdentityConstants.ApplicationScheme;
        }

        var clientId = context.Request.Query["client_id"].FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(clientId))
        {
            var tenant = context.RequestServices.GetRequiredService<ClientTenantResolver>().Resolve(clientId);
            if (tenant == Tenants.User)
            {
                return IdentityAuthenticationSchemes.User;
            }
        }

        if (context.Request.Cookies.ContainsKey(IdentityAuthenticationSchemes.UserCookieName)
            && !context.Request.Cookies.ContainsKey("blogopedia.ids.admin"))
        {
            return IdentityAuthenticationSchemes.User;
        }

        return IdentityConstants.ApplicationScheme;
    }
}
