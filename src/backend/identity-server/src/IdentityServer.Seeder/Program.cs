using Blogopedia.Hosting;
using Blogopedia.Observability;
using IdentityServer.Host.Configuration;
using IdentityServer.Host.Seed;
using IdentityServer.Host.Telemetry;

var builder = Host.CreateApplicationBuilder(args);
builder.AddBlogopediaWorkerHost();
builder.Services.AddIdentityServerServices(builder.Configuration);

using var host = builder.Build();
using var scope = host.Services.CreateScope();
var logger = scope.ServiceProvider.GetRequiredService<Serilog.ILogger>();
var seeder = scope.ServiceProvider.GetRequiredService<IdentitySeeder>();

logger.Here().MethodEntered();
using var activity = IdentityTelemetry.Source.StartActivity("identity.seeder.run");
try
{
    var result = await seeder.SeedAsync();
    logger.Here().Information(
        "Seeder finished. Resources={ResourceChanges} Roles={RoleChanges} Accounts={AccountChanges}",
        result.ResourceChanges,
        result.RoleChanges,
        result.AccountChanges);
    return 0;
}
catch (Exception exception)
{
    logger.Here().Error(exception, "Identity seeder failed");
    return 1;
}
finally
{
    logger.Here().MethodExited();
}
