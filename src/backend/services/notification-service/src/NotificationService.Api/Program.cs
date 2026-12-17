using Blogopedia.Hosting;
using NotificationService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.AddBlogopediaHost();
builder.Services.AddNotificationServices(builder.Configuration);

var app = builder.Build();
app.UseBlogopediaHost();
app.Run();

public partial class Program;
