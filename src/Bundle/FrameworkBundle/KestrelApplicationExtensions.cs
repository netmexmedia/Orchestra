using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Orchestra.Bridge.Kestrel;
using Orchestra.Component.Messenger;
using TaskScheduler = Orchestra.Component.Scheduler.TaskScheduler;

namespace Orchestra.Bundle.FrameworkBundle;

public static class KestrelApplicationExtensions
{
    public static WebApplicationBuilder AddOrchestraWorker(this WebApplicationBuilder builder, OrchestraKernel orchestraKernel)
    {
        builder.Services.AddHostedService(_ => new MessengerBackgroundWorker(
            orchestraKernel.Container.Get<MessageBus>(),
            orchestraKernel.Container.Has(typeof(TaskScheduler)) ? orchestraKernel.Container.Get<TaskScheduler>() : null));
        return builder;
    }

    public static void UseOrchestra(this WebApplication app, OrchestraKernel orchestraKernel, bool debug = true)
    {
        var httpKernel = orchestraKernel.Boot(debug);

        app.Run(async httpContext =>
        {
            var request = await KestrelHttpFoundationBridge.ToOrchestraRequestAsync(httpContext, httpContext.RequestAborted);
            var response = await httpKernel.HandleAsync(request, httpContext.RequestAborted);
            await KestrelHttpFoundationBridge.WriteOrchestraResponseAsync(httpContext, response, httpContext.RequestAborted);
        });
    }
}