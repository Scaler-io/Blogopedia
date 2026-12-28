using Blogopedia.Hosting;
using MediaProcessorWorker.Extensions;

var builder = Host.CreateApplicationBuilder(args);
builder.AddBlogopediaWorkerHost();
builder.Services.AddMediaProcessor(builder.Configuration);

var host = builder.Build();
host.Run();
