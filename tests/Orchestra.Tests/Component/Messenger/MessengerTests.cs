using Orchestra.Component.Messenger;
using Orchestra.Component.Messenger.Exception;
using Orchestra.Component.Messenger.Handler;
using Xunit;

namespace Orchestra.Tests.Component.Messenger;

public class MessengerTests
{
    private sealed record OrderPlaced(string OrderId);

    [Fact]
    public async Task DispatchAsync_ExecutesSyncHandlersInPriorityOrder_And_QueuesAsyncHandlers()
    {
        var bus = new MessageBus();
        var log = new List<string>();

        bus.AddHandler(new RegisteredHandler(typeof(OrderPlaced), (m, _) =>
        {
            log.Add($"sync-low:{((OrderPlaced)m).OrderId}");
            return Task.CompletedTask;
        }, Priority: 0, IsAsync: false));

        bus.AddHandler(new RegisteredHandler(typeof(OrderPlaced), (m, _) =>
        {
            log.Add($"sync-high:{((OrderPlaced)m).OrderId}");
            return Task.CompletedTask;
        }, Priority: 10, IsAsync: false));

        bus.AddHandler(new RegisteredHandler(typeof(OrderPlaced), (m, _) =>
        {
            log.Add($"async:{((OrderPlaced)m).OrderId}");
            return Task.CompletedTask;
        }, Priority: 5, IsAsync: true));

        await bus.DispatchAsync(new OrderPlaced("ORD-1"));

        Assert.Equal(["sync-high:ORD-1", "sync-low:ORD-1"], log);
        Assert.Equal(1, bus.PendingCount);

        var consumed = await bus.DrainAsync();
        Assert.Equal(1, consumed);
        Assert.Equal(["sync-high:ORD-1", "sync-low:ORD-1", "async:ORD-1"], log);
    }

    [Fact]
    public async Task ConsumeAsync_ProcessesUpToMaxMessages()
    {
        var bus = new MessageBus();
        var count = 0;

        bus.AddHandler(new RegisteredHandler(typeof(OrderPlaced), (_, _) =>
        {
            count++;
            return Task.CompletedTask;
        }, IsAsync: true));

        await bus.DispatchAsync(new OrderPlaced("1"));
        await bus.DispatchAsync(new OrderPlaced("2"));

        var processed = await bus.ConsumeAsync(maxMessages: 2);
        Assert.Equal(2, processed);
        Assert.Equal(2, count);
    }

    [Fact]
    public async Task DispatchAsync_UnregisteredMessage_ThrowsNoHandlerForMessageException()
    {
        var bus = new MessageBus();
        var ex = await Assert.ThrowsAsync<NoHandlerForMessageException>(() => bus.DispatchAsync(new OrderPlaced("X")));
        Assert.IsAssignableFrom<IMessengerException>(ex);
        Assert.Equal(typeof(OrderPlaced), ex.MessageType);
    }
}
