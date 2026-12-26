using Orchestra.Component.EventDispatcher;
using Orchestra.Component.EventDispatcher.Exception;
using Xunit;

namespace Orchestra.Tests.Component.EventDispatcher;

public class EventDispatcherTests
{
    private class SampleEvent : Event
    {
        public List<string> Log { get; } = [];
    }

    private class SampleSubscriber : IEventSubscriber
    {
        public IEnumerable<EventSubscription> GetSubscribedEvents()
        {
            yield return EventSubscription.For<SampleEvent>(e => e.Log.Add("sub-high"), priority: 50);
            yield return EventSubscription.For<SampleEvent>(async (e, _) =>
            {
                await Task.Yield();
                e.Log.Add("sub-low");
            }, priority: -10);
        }
    }

    [Fact]
    public async Task DispatchAsync_ExecutesListenersInPriorityOrder_AndPreservesFifoForTies()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        dispatcher.AddListener<SampleEvent>(e => e.Log.Add("default-1"));
        dispatcher.AddListener<SampleEvent>(e => e.Log.Add("high"), priority: 100);
        dispatcher.AddListener<SampleEvent>(e => e.Log.Add("default-2"));
        dispatcher.AddListener<SampleEvent>(e => e.Log.Add("low"), priority: -50);

        var result = await dispatcher.DispatchAsync(new SampleEvent());

        Assert.Equal(["high", "default-1", "default-2", "low"], result.Log);
    }

    [Fact]
    public async Task DispatchAsync_StopsExecutionWhenPropagationIsStopped()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        dispatcher.AddListener<SampleEvent>(e =>
        {
            e.Log.Add("first");
            e.StopPropagation();
        }, priority: 10);
        dispatcher.AddListener<SampleEvent>(e => e.Log.Add("second"), priority: 0);

        var result = await dispatcher.DispatchAsync(new SampleEvent());

        Assert.True(result.IsPropagationStopped);
        Assert.Equal(["first"], result.Log);
    }

    [Fact]
    public async Task AddSubscriber_RegistersAllSubscriptionsWithPriorities()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        dispatcher.AddSubscriber(new SampleSubscriber());
        dispatcher.AddListener<SampleEvent>(e => e.Log.Add("mid"), priority: 0);

        var result = await dispatcher.DispatchAsync(new SampleEvent());

        Assert.Equal(["sub-high", "mid", "sub-low"], result.Log);
    }

    [Fact]
    public async Task DispatchAsync_HonorsCancellationToken()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        dispatcher.AddListener<SampleEvent>(e => e.Log.Add("should-not-run"));

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => dispatcher.DispatchAsync(new SampleEvent(), cts.Token));
    }

    [Fact]
    public void HasListeners_And_RemoveListeners_UpdatesRegistrationState()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        Assert.False(dispatcher.HasListeners<SampleEvent>());

        dispatcher.AddListener<SampleEvent>(_ => { });
        Assert.True(dispatcher.HasListeners<SampleEvent>());

        dispatcher.RemoveListeners(typeof(SampleEvent));
        Assert.False(dispatcher.HasListeners<SampleEvent>());
    }

    [Fact]
    public void EventDispatchException_ImplementsComponentExceptionMarker()
    {
        var ex = new EventDispatchException("Dispatch failed", typeof(SampleEvent));
        Assert.IsAssignableFrom<IEventDispatcherException>(ex);
        Assert.Equal(typeof(SampleEvent), ex.EventType);
    }
}
