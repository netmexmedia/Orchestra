# Orchestra.Component.Messenger

Provides a priority-ordered command/event `MessageBus` supporting both immediate synchronous handlers and channel-backed asynchronous background workers.

## Dependencies
- `Orchestra.Contracts.Messenger`

## Basic Usage

```csharp
var bus = new MessageBus();

bus.AddHandler(new RegisteredHandler(typeof(OrderPlaced), async (msg, ct) =>
{
    await emailService.SendConfirmationAsync((OrderPlaced)msg, ct);
}, Priority: 10, IsAsync: true));

await bus.DispatchAsync(new OrderPlaced("ORD-100"));
await bus.DrainAsync(); // Or await bus.ConsumeAsync(cancellationToken: ct) in a worker
```

## Key Features & Extension Points
* Sync & Async Routing: Handlers with `IsAsync = false` run inline during `DispatchAsync`; handlers with `IsAsync = true` are queued on an unbounded `Channel<object>` for `ConsumeAsync` or `DrainAsync`.
* Priority Ordering: Higher `Priority` values run first with deterministic FIFO tie-breaking.

## Exceptions (`IMessengerException`)

| Exception                      | When Thrown                                                                               |
|--------------------------------|-------------------------------------------------------------------------------------------|
| `NoHandlerForMessageException` | Dispatching a message type with zero registered handlers.                                 |
| `InvalidHandlerException`      | A message handler class lacks its target method or has an unresolvable message parameter. |
