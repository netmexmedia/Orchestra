# Orchestra.Component.EventDispatcher

A priority-ordered, asynchronous event dispatcher supporting stoppable events and event subscribers.

## Dependencies
- `Orchestra.Contracts.EventDispatcher`

## Basic Usage

```csharp
var dispatcher = new EventDispatcher();

dispatcher.AddListener<UserRegisteredEvent>(async (e, ct) =>
{
    await welcomeMailer.SendAsync(e.User, ct);
}, priority: 10);

await dispatcher.DispatchAsync(new UserRegisteredEvent(user));
```

## Key Features & Extension Points
* Priority Ordering: Higher `priority` values execute first; equal priorities execute in registration order.
* Stoppable Events: Inherit from `Event` (or implement `IStoppableEvent`) and call `StopPropagation()` to halt downstream listeners.
* Subscribers: Implement `IEventSubscriber` and register multiple listeners via `AddSubscriber(...)` using `EventSubscription.For<TEvent>(...)`.

## Exceptions (`IEventDispatcherException`)

| Exception                | When Thrown                                                                  |
|--------------------------|------------------------------------------------------------------------------|
| `EventDispatchException` | Raised when an unrecoverable dispatch or listener registration error occurs. |

