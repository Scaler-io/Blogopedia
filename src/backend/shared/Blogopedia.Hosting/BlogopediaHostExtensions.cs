using Blogopedia.Contracts.Constants;
using Blogopedia.Observability;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace Blogopedia.Hosting;

public static class BlogopediaHostExtensions
{
    public static WebApplicationBuilder AddBlogopediaHost(
        this WebApplicationBuilder builder,
        Action<BlogopediaHostOptions>? configure = null)
    {
        var hostOptions = new BlogopediaHostOptions();
        configure?.Invoke(hostOptions);

        var openApi = builder.Configuration.GetSection(OpenApiOptions.SectionName).Get<OpenApiOptions>()
            ?? new OpenApiOptions();
        if (!openApi.Enabled)
        {
            hostOptions.EnableOpenApi = false;
        }

        builder.AddBlogopediaObservability();
        builder.Services.AddSingleton(hostOptions);
        builder.Services.AddSingleton(openApi);
        builder.Services.AddHealthChecks();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddAuthorization();

        if (hostOptions.MapControllers)
        {
            builder.Services.AddControllers();
            builder.Services.AddBlogopediaApiVersioning();
        }

        if (hostOptions.EnableOpenApi)
        {
            builder.Services.AddBlogopediaOpenApi(openApi, builder.Environment.ApplicationName);
        }

        return builder;
    }

    public static HostApplicationBuilder AddBlogopediaWorkerHost(this HostApplicationBuilder builder)
    {
        builder.AddBlogopediaObservability();
        return builder;
    }

    public static WebApplication UseBlogopediaHost(
        this WebApplication app,
        Action<WebApplication>? configure = null)
    {
        var hostOptions = app.Services.GetRequiredService<BlogopediaHostOptions>();
        var openApi = app.Services.GetRequiredService<OpenApiOptions>();

        app.UseMiddleware<CorrelationMiddleware>();
        app.UseSerilogRequestLogging();
        app.UseMiddleware<ExceptionHandlingMiddleware>();

        if (hostOptions.EnableOpenApi)
        {
            app.UseBlogopediaOpenApi(openApi);
        }

        hostOptions.ConfigureBeforeAuthorization?.Invoke(app);

        if (!app.Environment.IsDevelopment())
        {
            app.UseHttpsRedirection();
        }

        if (app.Services.GetService<BlogopediaDomainApiAuthenticationMarker>() is not null)
        {
            app.UseAuthentication();
            app.UseMiddleware<InternalMachineTokenMiddleware>();
        }

        app.UseAuthorization();
        app.MapHealthChecks(HealthPaths.Health);

        if (hostOptions.MapControllers)
        {
            app.MapControllers();
        }

        if (hostOptions.MapRazorPages)
        {
            app.MapRazorPages();
        }

        configure?.Invoke(app);
        return app;
    }
}
