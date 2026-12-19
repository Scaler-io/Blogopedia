using Blogopedia.Hosting;
using Gateway.Api.Configuration;

var builder = WebApplication.CreateBuilder(args);

builder.AddBlogopediaHost(options => options.ConfigureBeforeAuthorization = app => app.UseGatewayPipeline());
builder.Services.AddGatewayServices(builder.Configuration);

var app = builder.Build();
app.UseBlogopediaHost(app => app.MapGatewayEndpoints());
app.Run();

public partial class Program;
