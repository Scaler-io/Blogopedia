using Blogopedia.Hosting;
using MediaProcessorWorker;

var builder = Host.CreateApplicationBuilder(args);
builder.AddBlogopediaWorkerHost();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
