using Blogopedia.Hosting;

var builder = WebApplication.CreateBuilder(args);
builder.AddBlogopediaHost();

var app = builder.Build();
app.UseBlogopediaHost();
app.Run();

public partial class Program;
