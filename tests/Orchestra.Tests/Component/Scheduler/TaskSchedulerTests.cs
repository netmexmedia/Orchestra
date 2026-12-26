using Orchestra.Bundle.MessengerBundle.DependencyInjection.Compiler;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.Messenger;
using Orchestra.Component.Scheduler;
using Orchestra.Contracts.Messenger;
using TaskScheduler = Orchestra.Component.Scheduler.TaskScheduler;

namespace Orchestra.Tests.Component.Scheduler;

public sealed class TaskSchedulerTests
{
    public sealed record PingMessage(string Text);

    [AsMessageHandler]
    public sealed class PingHandler(List<string> sink)
    {
        public void InvokeAsync(PingMessage msg) => sink.Add(msg.Text);
    }

    [Fact]
    public async Task TaskScheduler_DispatchesDuePeriodicTask_OntoMessageBus()
    {
        var sink = new List<string>();
        var bus = new MessageBus();
        var container = new ContainerBuilder();
        container.RegisterInstance(sink);
        container.RegisterInstance(bus);
        container.RegisterInstance<IMessageBus>(bus);
        container.Register<PingHandler>();
        container.Definitions[typeof(PingHandler)].AddTag("messenger.message_handler", new Dictionary<string, object?>
        {
            ["message"] = typeof(PingMessage),
            ["method"] = nameof(PingHandler.InvokeAsync),
            ["priority"] = 0,
            ["async"] = false
        });
        container.AddCompilerPass(new RegisterMessageHandlersPass());
        container.Compile();

        var scheduler = new TaskScheduler(bus);
        scheduler.AddTask(new RecurringTask("Ping", TimeSpan.FromMilliseconds(10), () => new PingMessage("tick")));

        await Task.Delay(25);
        var count = await scheduler.RunDueTasksAsync();

        Assert.Equal(1, count);
        Assert.Single(sink);
        Assert.Equal("tick", sink[0]);
    }
}