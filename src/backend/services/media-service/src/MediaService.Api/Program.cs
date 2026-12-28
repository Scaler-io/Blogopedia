using Blogopedia.Hosting;
using MediaService.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.AddBlogopediaHost();
builder.Services.AddMediaApi(builder.Configuration);

var app = builder.Build();
app.UseBlogopediaHost();
app.Run();

public partial class Program;
