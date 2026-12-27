using Blogopedia.Hosting;
using IdentityServer.Host.Configuration;

var builder = WebApplication.CreateBuilder(args);
builder.AddBlogopediaHost(options =>
{
    options.EnableOpenApi = false;
    options.MapControllers = false;
    options.MapRazorPages = true;
    options.ConfigureBeforeAuthorization = app =>
    {
        app.UseStaticFiles();
        app.UseRouting();
        app.UseIdentityServer();
        app.UseMiddleware<IdentityServer.Host.Services.AccountReturnMiddleware>();
    };
});
builder.Services.AddIdentityServerServices(builder.Configuration);

var app = builder.Build();
await app.Services.MigrateIdentityStoresAsync();
app.UseBlogopediaHost();
app.Run();

public partial class Program;
