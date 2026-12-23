using Orchestra.Bundle.FrameworkBundle;
using OrchestraApp;

var builder = WebApplication.CreateBuilder(args);
var kernel = new Kernel(builder.Environment.ContentRootPath, builder.Environment.IsDevelopment());

if (args.Length > 0)
{
    var console = kernel.Inner.BootConsole();
    return await console.RunAsync(args);
}

builder.AddOrchestraWorker(kernel.Inner);

var app = builder.Build();
app.UseOrchestra(kernel.Inner, debug: app.Environment.IsDevelopment());
app.Run();
return 0;
