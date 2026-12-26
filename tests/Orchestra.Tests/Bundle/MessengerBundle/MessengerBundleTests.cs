using Orchestra.Bundle.FrameworkBundle;
using Orchestra.Component.Messenger;
using Orchestra.Component.Messenger.Exception;
using Orchestra.Contracts.Mailer;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Notifier;
using TaskScheduler = Orchestra.Component.Scheduler.TaskScheduler;

namespace Orchestra.Tests.Bundle.MessengerBundle;

public sealed class MessengerBundleTests
{
    public sealed record OrderCreated(string OrderNumber);
    public sealed record AsyncInvoice(string InvoiceId);
    public sealed class CleanupHeartbeat;

    public sealed class OrderCreatedHandler(List<string> log)
    {
        public Task InvokeAsync(OrderCreated message, CancellationToken ct)
        {
            log.Add($"sync:{message.OrderNumber}");
            return Task.CompletedTask;
        }
    }

    public sealed class AsyncInvoiceHandler(List<string> log)
    {
        public Task InvokeAsync(AsyncInvoice message, CancellationToken ct)
        {
            log.Add($"async:{message.InvoiceId}");
            return Task.CompletedTask;
        }
    }

    public sealed class CleanupHeartbeatHandler(List<string> log)
    {
        public Task InvokeAsync(CleanupHeartbeat message, CancellationToken ct)
        {
            log.Add("heartbeat");
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task MessengerBundle_WiresSyncAndAsyncHandlers_ViaCompilerPass()
    {
        var tempConfig = Path.Combine(Path.GetTempPath(), $"orchestra_msg_{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(tempConfig, "packages"));

        try
        {
            File.WriteAllText(Path.Combine(tempConfig, "bundles.yaml"), """
                bundles:
                  Orchestra.Bundle.FrameworkBundle.FrameworkBundle: [all]
                  Orchestra.Bundle.MessengerBundle.MessengerBundle: [all]
                """);

            File.WriteAllText(Path.Combine(tempConfig, "packages", "messenger.yaml"), """
                messenger:
                  mailer_dsn: null://null
                """);

            var log = new List<string>();
            var kernel = new OrchestraKernel()
                .SetConfigDirectory(tempConfig)
                .ConfigureServices(c =>
                {
                    c.RegisterInstance(log);

                    var syncDef = c.Register<OrderCreatedHandler>();
                    syncDef.AddTag("messenger.message_handler");

                    var asyncDef = c.Register<AsyncInvoiceHandler>();
                    asyncDef.AddTag("messenger.message_handler", new Dictionary<string, object?>
                    {
                        ["async"] = true
                    });
                });

            kernel.Boot(debug: true);

            var bus = kernel.Container.Get<IMessageBus>();
            Assert.NotNull(kernel.Container.Get<IMailer>());
            Assert.NotNull(kernel.Container.Get<INotifier>());

            await bus.DispatchAsync(new OrderCreated("ORD-100"));
            Assert.Single(log);
            Assert.Equal("sync:ORD-100", log[0]);

            await bus.DispatchAsync(new AsyncInvoice("INV-200"));
            Assert.Single(log); // Queued, not executed yet

            var consumed = await kernel.Container.Get<MessageBus>().ConsumeAsync(maxMessages: 1);
            Assert.Equal(1, consumed);
            Assert.Equal("async:INV-200", log[1]);
        }
        finally
        {
            Directory.Delete(tempConfig, recursive: true);
        }
    }

    [Fact]
    public async Task MessengerBundle_RegistersPeriodicTasks_AndThrowsDomainExceptionWhenUnhandled()
    {
        var log = new List<string>();
        var kernel = new OrchestraKernel()
            .AddBundle<Orchestra.Bundle.MessengerBundle.MessengerBundle>()
            .ConfigureServices(c =>
            {
                c.RegisterInstance(log);

                var taskDef = c.Register<CleanupHeartbeat>();
                taskDef.AddTag("scheduler.periodic_task", new Dictionary<string, object?>
                {
                    ["interval"] = 1,
                    ["description"] = "Test heartbeat"
                });

                var handlerDef = c.Register<CleanupHeartbeatHandler>();
                handlerDef.AddTag("messenger.message_handler");
            });

        kernel.Boot(debug: true);

        var scheduler = kernel.Container.Get<TaskScheduler>();
        Assert.Single(scheduler.Tasks);

        var bus = kernel.Container.Get<IMessageBus>();
        await Assert.ThrowsAsync<NoHandlerForMessageException>(() => bus.DispatchAsync("unhandled-string-message"));
    }
}
