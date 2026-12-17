using Blogopedia.Hosting;

var builder = WebApplication.CreateBuilder(args);
builder.AddBlogopediaHost(options =>
{
    options.EnableOpenApi = false;
    options.MapControllers = false;
});

var app = builder.Build();
app.UseBlogopediaHost(host => host.MapGet("/", () => "Identity Server"));
app.Run();

public partial class Program;
