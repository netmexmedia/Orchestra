# WebProfilerBundle

Symfony-inspired request profiler and web debug toolbar bundle for **Orchestra**—capturing request/response details, security context, database queries, dispatched events, messenger envelopes, exceptions, `X-Debug-Token` headers, bottom-docked debug toolbar, and HTML/JSON `/_profiler` inspection UI.

## Directory Structure

```text
WebProfilerBundle/
├── Collector/
│   ├── DbQueryCollector.cs
│   ├── EventCollector.cs
│   ├── ExceptionCollector.cs
│   ├── IDataCollector.cs
│   ├── MessengerCollector.cs
│   ├── RequestCollector.cs
│   └── SecurityCollector.cs
├── Controller/
│   └── ProfilerController.cs
├── DependencyInjection/
│   ├── WebProfilerConfiguration.cs
│   ├── WebProfilerExtension.cs
│   ├── WebProfilerParameters.cs
│   └── WebProfilerTags.cs
├── EventListener/
│   └── WebProfilerListener.cs
├── Profiler/
│   ├── ProfilerPageRenderer.cs
│   ├── ProfilerStorage.cs
│   ├── RequestProfile.cs
│   └── WebDebugToolbarRenderer.cs
├── Resources/
│   └── config/
│       └── web_profiler.yaml
└── WebProfilerBundle.cs
```

## Configuration
Configure profiler behavior in `config/packages/web_profiler.yaml` (validated automatically against `WebProfilerConfiguration`):
```yaml
web_profiler:
  toolbar: true
  max_profiles: 50
```

## Registered Services

| Service / Contract        | Implementation            | Description                                                                                                     |
|---------------------------|---------------------------|-----------------------------------------------------------------------------------------------------------------|
| `ProfilerStorage`         | `ProfilerStorage`         | Thread-safe in-memory ring buffer storing up to` %web_profiler.max_profiles%` request profiles                  |
| `WebDebugToolbarRenderer` | `WebDebugToolbarRenderer` | Renders the bottom-docked HTML debug toolbar with status, route, timing, DB query count, and exception badges   |
| `ProfilerPageRenderer`    | `ProfilerPageRenderer`    | Renders the HTML `/_profiler` index and multi-panel `/_profiler/{token}` dashboard                              |
| `WebProfilerListener`     | `WebProfilerListener`     | Event subscriber running all `IDataCollectors`, setting `X-Debug-Token` headers, and injecting the HTML toolbar |
| `RequestCollector`        | `RequestCollector`        | Collects request/response headers, query/post parameters, session ID, and response cookies                      |
| `SecurityCollector`       | `SecurityCollector`       | Collects authenticated user identifier, direct roles, and `RoleHierarchy` effective roles                       |
| `DbQueryCollector`        | `DbQueryCollector`        | Collects SQL statements, bindings, timings, and errors from `IDbQueryLogger`                                    |
| `EventCollector`          | `EventCollector`          | Collects dispatched kernel lifecycle events during the request                                                  |
| `MessengerCollector`      | `MessengerCollector`      | Collects dispatched messages, transports, and stamps during the request                                         |
| `ExceptionCollector`      | `ExceptionCollector`      | Collects exception type, message, stack trace, and inner exceptions                                             |
| `ProfilerController`      | `ProfilerController`      | Exposes `/_profiler` and `/_profiler/{token}` HTML dashboard & JSON endpoints (`?format=json` / `Accept`)       |

# Service Tags
* `profiler.data_collector` : Registers an `IDataCollector` implementation into `WebProfilerListener` (any service implementing `IDataCollector` is also autoconfigured).