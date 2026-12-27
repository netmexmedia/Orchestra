# Orchestra.Component.Broadcast

Provides a real-time topic pub-sub hub (`InMemoryHub`) and a Server-Sent Events (SSE) HTTP endpoint (`BroadcastController`).

## Dependencies
- `Orchestra.Contracts.Broadcast`
- `Orchestra.Contracts.Service`
- `Orchestra.Component.HttpFoundation`
- `Orchestra.Component.Routing`

## Basic Usage

```csharp
var hub = new InMemoryHub();

// Publish an update to subscribers listening on "orders/42" or "*"
await hub.PublishAsync(new Update(["orders/42"], "{\"status\":\"shipped\"}", Type: "order.updated"));
```

## Key Features & Extension Points
* `InMemoryHub`: Channel-backed thread-safe pub-sub hub supporting exact topic matching and * wildcard subscriptions.
* `BroadcastController`: Exposes `GET /broadcast?topic=...` returning `text/event-stream` SSE frames with automatic keepalive fallback.
* Custom Hubs: Implement `IHub` from `Orchestra.Contracts.Broadcast`.

## Exceptions (`IBroadcastException`)

| Exception            | When Thrown                                                                               |
|----------------------|-------------------------------------------------------------------------------------------|
| `BroadcastException` | Raised when a broadcast publish or subscription stream encounters an unrecoverable error. |
