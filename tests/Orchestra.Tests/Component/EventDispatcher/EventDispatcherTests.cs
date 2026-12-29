using Orchestra.Component.EventDispatcher;
using Orchestra.Component.EventDispatcher.Attribute;
using Orchestra.Component.EventDispatcher.Debug;
using Orchestra.Component.EventDispatcher.Event;
using Orchestra.Component.EventDispatcher.Exception;
using Orchestra.Contracts.EventDispatcher;
using Xunit;
using Dispatcher = Orchestra.Component.EventDispatcher.EventDispatcher;

namespace Orchestra.Tests.Component.EventDispatcher;

public class EventDispatcherTests
{
    private sealed class SampleEvent : Event
    {
        public List<string> Log { get; } = [];
    }

    private sealed class OtherEvent : Event;

    private sealed class SampleSubscriber : IEventSubscriber
    {
        public IEnumerable<EventSubscription> GetSubscribedEvents()
        {
            yield return EventSubscription.For<SampleEvent>(e => e.Log.Add("sub-high"), priority: 50);
            yield return EventSubscription.For<SampleEvent>(async (e, _) =>
            {
                await Task.Yield();
                e.Log.Add("sub-low");
            }, priority: -10);
            yield return EventSubscription.For<OtherEvent>(_ => { }, priority: 5);
        }
    }

    [AsEventListener(typeof(SampleEvent), Method = nameof(OnSample), Priority = 25, Dispatcher = "event_dispatcher")]
    private sealed class SampleAttributedListener
    {
        public void OnSample(SampleEvent _) { }
    }

    [Fact]
    public async Task DispatchAsync_ExecutesListenersInPriorityOrder_AndPreservesFifoForTies()
    {
        var dispatcher = new Dispatcher();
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
        var dispatcher = new Dispatcher();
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
    public async Task RemoveListener_RemovesSpecificSyncOrAsyncDelegate_WithoutAffectingOthers()
    {
        var dispatcher = new Dispatcher();
        Action<SampleEvent> syncHandler = e => e.Log.Add("sync");
        Func<SampleEvent, CancellationToken, Task> asyncHandler = (e, _) =>
        {
            e.Log.Add("async");
            return Task.CompletedTask;
        };

        dispatcher.AddListener(syncHandler, priority: 10);
        dispatcher.AddListener(asyncHandler, priority: 5);

        Assert.True(dispatcher.RemoveListener(syncHandler));
        Assert.False(dispatcher.RemoveListener(syncHandler));

        var result = await dispatcher.DispatchAsync(new SampleEvent());

        Assert.Equal(["async"], result.Log);
    }

    [Fact]
    public async Task AddSubscriber_And_RemoveSubscriber_ManageAllSubscriptions()
    {
        var dispatcher = new Dispatcher();
        var subscriber = new SampleSubscriber();

        dispatcher.AddSubscriber(subscriber);
        dispatcher.AddListener<SampleEvent>(e => e.Log.Add("mid"), priority: 0);

        Assert.True(dispatcher.HasListeners<SampleEvent>());
        Assert.True(dispatcher.HasListeners<OtherEvent>());

        var firstRun = await dispatcher.DispatchAsync(new SampleEvent());
        Assert.Equal(["sub-high", "mid", "sub-low"], firstRun.Log);

        dispatcher.RemoveSubscriber(subscriber);

        Assert.False(dispatcher.HasListeners<OtherEvent>());
        var secondRun = await dispatcher.DispatchAsync(new SampleEvent());
        Assert.Equal(["mid"], secondRun.Log);
    }

    [Fact]
    public void InspectionMethods_ReturnListenersPrioritiesAndHasListenersState()
    {
        var dispatcher = new Dispatcher();
        Assert.False(dispatcher.HasListeners());
        Assert.False(dispatcher.HasListeners<SampleEvent>());

        Action<SampleEvent> low = _ => { };
        Action<SampleEvent> high = _ => { };

        dispatcher.AddListener(low, priority: -5);
        dispatcher.AddListener(high, priority: 42);

        Assert.True(dispatcher.HasListeners());
        Assert.True(dispatcher.HasListeners(typeof(SampleEvent)));
        Assert.Equal([high, low], dispatcher.GetListeners<SampleEvent>());
        Assert.Equal(42, dispatcher.GetListenerPriority<SampleEvent>(high));
        Assert.Equal(-5, dispatcher.GetListenerPriority<SampleEvent>(low));
        Assert.Null(dispatcher.GetListenerPriority<OtherEvent>(high));

        dispatcher.RemoveListeners(typeof(SampleEvent));
        Assert.False(dispatcher.HasListeners());
    }

    [Fact]
    public async Task DispatchAsync_IsSafeUnderConcurrentDispatchesAndMidDispatchMutations()
    {
        var dispatcher = new Dispatcher();
        var midDispatchAddedCount = 0;

        dispatcher.AddListener<SampleEvent>(e =>
        {
            e.Log.Add("primary");
            dispatcher.AddListener<SampleEvent>(_ => Interlocked.Increment(ref midDispatchAddedCount));
        }, priority: 10);

        // First dispatch takes a snapshot of listeners; mid-dispatch addition must not throw or run in same wave
        var first = await dispatcher.DispatchAsync(new SampleEvent());
        Assert.Equal(["primary"], first.Log);
        Assert.Equal(0, midDispatchAddedCount);

        // Concurrent dispatches execute safely
        await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => dispatcher.DispatchAsync(new SampleEvent())));

        Assert.True(midDispatchAddedCount >= 16);
    }

    [Fact]
    public async Task DispatchAsync_HonorsCancellationToken()
    {
        var dispatcher = new Dispatcher();
        dispatcher.AddListener<SampleEvent>(e => e.Log.Add("should-not-run"));

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => dispatcher.DispatchAsync(new SampleEvent(), cts.Token));
    }

    [Fact]
    public async Task ImmutableEventDispatcher_AllowsDispatch_AndThrowsOnMutation()
    {
        var inner = new Dispatcher();
        inner.AddListener<SampleEvent>(e => e.Log.Add("immutable-ok"));

        var immutable = new ImmutableEventDispatcher(inner);

        var result = await immutable.DispatchAsync(new SampleEvent());
        Assert.Equal(["immutable-ok"], result.Log);
        Assert.True(immutable.HasListeners<SampleEvent>());

        Assert.Throws<InvalidOperationException>(() => immutable.AddListener<SampleEvent>(_ => { }));
        Assert.Throws<InvalidOperationException>(() => immutable.RemoveListeners(typeof(SampleEvent)));
        Assert.Throws<InvalidOperationException>(() => immutable.AddSubscriber(new SampleSubscriber()));
        Assert.Throws<InvalidOperationException>(() => immutable.RemoveSubscriber(new SampleSubscriber()));
    }

    [Fact]
    public async Task TraceableEventDispatcher_TracksCalledListenersOrphanedEventsAndReset()
    {
        var inner = new Dispatcher();
        Action<SampleEvent> called = e =>
        {
            e.Log.Add("traced");
            e.StopPropagation();
        };
        Action<SampleEvent> skippedAfterStop = e => e.Log.Add("skipped");

        inner.AddListener(called, priority: 10);
        inner.AddListener(skippedAfterStop, priority: 0);

        var traceable = new TraceableEventDispatcher(inner);

        await traceable.DispatchAsync(new SampleEvent());
        await traceable.DispatchAsync(new OtherEvent());

        var trace = Assert.Single(traceable.CalledListeners);
        Assert.Equal(typeof(SampleEvent), trace.EventType);
        Assert.Equal(10, trace.Priority);
        Assert.True(trace.StoppedPropagation);

        var orphan = Assert.Single(traceable.OrphanedEvents);
        Assert.Equal(typeof(OtherEvent), orphan);

        var uncalled = Assert.Single(traceable.NotCalledListeners);
        Assert.Equal(typeof(SampleEvent), uncalled.EventType);
        Assert.Same(skippedAfterStop, uncalled.Listener);

        traceable.Reset();
        Assert.Empty(traceable.CalledListeners);
        Assert.Empty(traceable.OrphanedEvents);
        Assert.Equal(2, traceable.NotCalledListeners.Count);
    }

    [Fact]
    public void GenericEvent_And_AsEventListenerAttribute_ExposeMetadata()
    {
        var generic = new GenericEvent<string>("order-42", new Dictionary<string, object?> { ["total"] = 99.5m });
        Assert.Equal("order-42", generic.Subject);
        Assert.True(generic.HasArgument("total"));
        Assert.Equal(99.5m, generic.GetArgument("total"));
        generic.SetArgument("currency", "EUR");
        Assert.Equal("EUR", generic["currency"]);
        Assert.Throws<ArgumentException>(() => generic.GetArgument("missing"));

        var attr = (AsEventListenerAttribute)System.Attribute.GetCustomAttribute(
            typeof(SampleAttributedListener),
            typeof(AsEventListenerAttribute))!;

        Assert.Equal(typeof(SampleEvent), attr.EventType);
        Assert.Equal(nameof(SampleAttributedListener.OnSample), attr.Method);
        Assert.Equal(25, attr.Priority);
        Assert.Equal("event_dispatcher", attr.Dispatcher);
    }

    [Fact]
    public void EventDispatchException_ImplementsComponentExceptionMarker()
    {
        var ex = new EventDispatchException("Dispatch failed", typeof(SampleEvent));
        Assert.IsAssignableFrom<IEventDispatcherException>(ex);
        Assert.Equal(typeof(SampleEvent), ex.EventType);
    }
}
