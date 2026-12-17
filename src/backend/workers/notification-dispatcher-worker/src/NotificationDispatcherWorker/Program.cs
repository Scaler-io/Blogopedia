using Blogopedia.Hosting;
using NotificationDispatcherWorker;

var builder = Host.CreateApplicationBuilder(args);
builder.AddBlogopediaWorkerHost();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
