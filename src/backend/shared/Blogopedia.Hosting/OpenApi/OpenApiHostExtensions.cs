using System.Reflection;
using Blogopedia.Contracts.Constants;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Blogopedia.Hosting;

public static class OpenApiHostExtensions
{
    public static IServiceCollection AddBlogopediaOpenApi(
        this IServiceCollection services,
        OpenApiOptions openApi,
        string applicationName)
    {
        var catalog = new OpenApiExampleCatalog();
        catalog.AddAssembly(typeof(OpenApiExampleCatalog).Assembly);
        TryAddApplicationAssembly(catalog, applicationName);

        services.AddSingleton(catalog);

        foreach (var documentName in openApi.GetDocumentNames())
        {
            services.AddOpenApi(documentName, options =>
            {
                options.ShouldInclude = description => ApiVersions.MatchesPath(description.RelativePath, documentName);
                options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
                options.AddDocumentTransformer<OpenApiInfoDocumentTransformer>();
                options.AddOperationTransformer<CorrelationHeaderOperationTransformer>();
                options.AddOperationTransformer<OpenApiHeaderOperationTransformer>();
                options.AddOperationTransformer<OpenApiExampleOperationTransformer>();
            });
        }

        return services;
    }

    public static IServiceCollection AddBlogopediaOpenApiExamples(this IServiceCollection services, params Assembly[] assemblies)
    {
        var catalog = services.LastOrDefault(descriptor => descriptor.ServiceType == typeof(OpenApiExampleCatalog))
            ?.ImplementationInstance as OpenApiExampleCatalog;

        if (catalog is null)
        {
            catalog = new OpenApiExampleCatalog();
            services.AddSingleton(catalog);
        }

        foreach (var assembly in assemblies)
        {
            catalog.AddAssembly(assembly);
        }

        return services;
    }

    public static WebApplication UseBlogopediaOpenApi(this WebApplication app, OpenApiOptions openApi)
    {
        app.MapOpenApi();
        if (!app.Environment.IsDevelopment())
        {
            return app;
        }

        app.UseSwaggerUI(options =>
        {
            options.RoutePrefix = "swagger";
            if (openApi.PersistAuthorization)
            {
                options.EnablePersistAuthorization();
            }

            foreach (var documentName in openApi.GetDocumentNames())
            {
                options.SwaggerEndpoint($"/openapi/{documentName}.json", $"{openApi.Title} {documentName}");
            }
        });

        return app;
    }

    private static void TryAddApplicationAssembly(OpenApiExampleCatalog catalog, string applicationName)
    {
        if (string.IsNullOrWhiteSpace(applicationName))
        {
            return;
        }

        try
        {
            catalog.AddAssembly(Assembly.Load(applicationName));
        }
        catch (Exception exception) when (exception is FileNotFoundException or FileLoadException or BadImageFormatException)
        {
            var entryAssembly = Assembly.GetEntryAssembly();
            if (entryAssembly is not null)
            {
                catalog.AddAssembly(entryAssembly);
            }
        }
    }
}
