using Orchestra.Component.EventDispatcher;
using Orchestra.Component.Messenger;
using Orchestra.Component.Messenger.Event;
using Orchestra.Component.Messenger.Exception;
using Orchestra.Component.Messenger.Handler;
using Orchestra.Component.Messenger.Middleware;
using Orchestra.Component.Messenger.Retry;
using Orchestra.Component.Messenger.Serializer;
using Orchestra.Component.Messenger.Transport;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Messenger.Stamp;
using Xunit;

namespace Orchestra.Tests.Component.Messenger;

public class MessengerTests
{
    public sealed record OrderPlaced(string OrderId);
    public sealed record CalculateTax(decimal Amount);

    private sealed class TaxHandler : IMessageHandler<CalculateTax, decimal>
    {
        public Task<decimal> HandleAsync(CalculateTax message, CancellationToken cancellationToken = default)
            => Task.FromResult(message.Amount * 0.21m);
    }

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

    [Fact]
    public async Task HandledStamp_CapturesHandlerNameAndReturnValue()
    {
        var bus = new MessageBus();
        bus.AddHandler(RegisteredHandler.FromHandler(new TaxHandler()));

        var envelope = await bus.DispatchEnvelopeAsync(new CalculateTax(100m));
        var handled = envelope.Last<HandledStamp>();

        Assert.NotNull(handled);
        Assert.Equal(21.00m, handled.Result);
        Assert.Contains(nameof(TaxHandler), handled.HandlerName);
    }

    [Fact]
    public async Task SyncHandlerFailure_ThrowsHandlerFailedException_WithEnvelopeAndInnerExceptions()
    {
        var bus = new MessageBus();
        bus.AddHandler(new RegisteredHandler(
            typeof(OrderPlaced),
            (_, _) => throw new InvalidOperationException("Inventory locked"),
            HandlerName: "ReserveInventoryHandler"));

        var ex = await Assert.ThrowsAsync<HandlerFailedException>(() => bus.DispatchAsync(new OrderPlaced("ORD-9")));
        Assert.IsAssignableFrom<IMessengerException>(ex);
        Assert.Equal("ORD-9", ((OrderPlaced)ex.Envelope.Message).OrderId);
        var inner = Assert.Single(ex.InnerExceptions);
        Assert.Equal("Inventory locked", inner.Message);
    }

    [Fact]
    public async Task UnrecoverableException_BypassesRetries_AndRoutesDirectlyToFailedTransport()
    {
        var failedTransport = new InMemoryFailedMessageTransport();
        var retryStrategy = new MultiplierRetryStrategy(maxRetries: 5, delay: TimeSpan.FromMilliseconds(1));
        var bus = new MessageBus(retryStrategy: retryStrategy, failedTransport: failedTransport);

        var attempts = 0;
        bus.AddHandler(new RegisteredHandler(
            typeof(OrderPlaced),
            (_, _) =>
            {
                attempts++;
                throw new UnrecoverableMessageHandlingException("Invalid payload schema");
            },
            IsAsync: true));

        await bus.DispatchAsync(new OrderPlaced("BAD-1"));
        await bus.DrainAsync();

        Assert.Equal(1, attempts);
        var failed = Assert.Single(await failedTransport.AllAsync());
        Assert.True(failed.Envelope.Has<SentToFailureTransportStamp>());
    }

    [Fact]
    public void MultiplierRetryStrategy_HandlesExtremeRetryCountsWithoutOverflow()
    {
        var strategy = new MultiplierRetryStrategy(maxRetries: 5000, delay: TimeSpan.FromSeconds(1), multiplier: 2.0);
        var envelope = Envelope.Wrap(new OrderPlaced("1"), new RedeliveryStamp(2000, DateTimeOffset.UtcNow));

        var wait = strategy.GetWaitingTime(envelope);
        Assert.True(wait > TimeSpan.Zero);
    }

    [Fact]
    public async Task JsonMessageSerializer_RoundTripsMessageAndStamps()
    {
        var serializer = new JsonMessageSerializer();
        var original = Envelope.Wrap(
            new OrderPlaced("ORD-55"),
            new BusNameStamp("commands"),
            new TransportMessageIdStamp("tx-55"),
            DelayStamp.FromSeconds(5));

        var encoded = serializer.Encode(original);
        var decoded = serializer.Decode(encoded);

        Assert.Equal(new OrderPlaced("ORD-55"), decoded.Message);
        Assert.Equal("commands", decoded.Last<BusNameStamp>()?.BusName);
        Assert.Equal("tx-55", decoded.Last<TransportMessageIdStamp>()?.Id);
        Assert.Equal(TimeSpan.FromSeconds(5), decoded.Last<DelayStamp>()?.Delay);
    }

    [Fact]
    public async Task SendMessageMiddleware_And_Worker_ProcessTransportMessagesAndEmitEvents()
    {
        var dispatcher = new Orchestra.Component.EventDispatcher.EventDispatcher();
        var lifecycle = new List<string>();

        dispatcher.AddListener<WorkerStartedEvent>(_ => lifecycle.Add("started"));
        dispatcher.AddListener<WorkerMessageReceivedEvent>(_ => lifecycle.Add("received"));
        dispatcher.AddListener<WorkerMessageHandledEvent>(_ => lifecycle.Add("handled"));
        dispatcher.AddListener<WorkerStoppedEvent>(_ => lifecycle.Add("stopped"));

        var serializer = new JsonMessageSerializer();
        var transport = new InMemoryTransport("async_orders", serializer);
        var senders = new SendersLocator();
        senders.AddSender(typeof(OrderPlaced), "async_orders", transport);

        var handledOrders = new List<string>();
        var handlers = new HandlersLocator([
            new RegisteredHandler(typeof(OrderPlaced), (m, _) =>
            {
                handledOrders.Add(((OrderPlaced)m).OrderId);
                return Task.CompletedTask;
            }, HandlerName: "OrderPlacedHandler")
        ]);

        var traceable = new TraceableMiddleware();
        var bus = new MessageBus([
            traceable,
            new AddBusNameStampMiddleware("default"),
            new SendMessageMiddleware(senders, dispatcher),
            new HandleMessageMiddleware(handlers)
        ]);

        // Dispatch routes to InMemoryTransport instead of handling synchronously
        await bus.DispatchAsync(new OrderPlaced("ORD-77"));
        Assert.Empty(handledOrders);
        Assert.Single(transport.Sent);

        // Worker consumes from InMemoryTransport and invokes HandleMessageMiddleware
        var worker = new Worker(
            new Dictionary<string, IReceiver> { ["async_orders"] = transport },
            bus,
            dispatcher);

        var count = await worker.RunAsync(new WorkerOptions(Sleep: TimeSpan.Zero, MessageLimit: 1));
        Assert.Equal(1, count);
        Assert.Equal(["ORD-77"], handledOrders);
        Assert.Single(transport.Acknowledged);
        Assert.Equal(["started", "received", "handled", "stopped"], lifecycle);
        Assert.Equal(2, traceable.Traces.Count);
    }

    [Fact]
    public async Task RoutableMessageBus_RoutesByBusNameStamp_And_DispatchAfterCurrentBusDefersNestedDispatch()
    {
        var executed = new List<string>();
        var deferMiddleware = new DispatchAfterCurrentBusMiddleware();

        var commandBus = new MessageBus([deferMiddleware]);
        var eventBus = new MessageBus([deferMiddleware]);

        var routableBus = new RoutableMessageBus(new Dictionary<string, IMessageBus>
        {
            ["command"] = commandBus,
            ["event"] = eventBus
        });

        commandBus.AddHandler(new RegisteredHandler(typeof(OrderPlaced), async (m, ct) =>
        {
            var order = (OrderPlaced)m;
            executed.Add($"command:start:{order.OrderId}");
            await routableBus.DispatchEnvelopeAsync(
                new CalculateTax(50m),
                [new BusNameStamp("event"), new DispatchAfterCurrentBusStamp()],
                ct);
            executed.Add($"command:end:{order.OrderId}");
        }));

        eventBus.AddHandler(new RegisteredHandler(typeof(CalculateTax), (m, _) =>
        {
            executed.Add($"event:tax:{((CalculateTax)m).Amount}");
            return Task.CompletedTask;
        }));

        await routableBus.DispatchEnvelopeAsync(new OrderPlaced("ORD-88"), [new BusNameStamp("command")]);

        Assert.Equal(["command:start:ORD-88", "command:end:ORD-88", "event:tax:50"], executed);
    }
}
