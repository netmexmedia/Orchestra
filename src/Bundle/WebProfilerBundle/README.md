# WebProfilerBundle

Symfony-inspired request profiler and web debug toolbar bundle for **Orchestra**—capturing request timing, matched routes, controllers, status codes, authenticated users, `X-Debug-Token` headers, and `/_profiler` inspection endpoints.

## Directory Structure

```text
WebProfilerBundle/
├── Controller/
│   └── ProfilerController.cs
├── DependencyInjection/
│   ├── WebProfilerExtension.cs
│   └── WebProfilerParameters.cs
├── EventListener/
│   └── WebProfilerListener.cs
├── Profiler/
│   ├── ProfilerStorage.cs
│   ├── RequestProfile.cs
│   └── WebDebugToolbarRenderer.cs
├── Resources/
│   └── config/
│       └── web_profiler.yaml
└── WebProfilerBundle.cs
```

## Configuration
Configure profiler behavior in `config/packages/web_profiler.yaml`:
```yaml
web_profiler:
  toolbar: true
  max_profiles: 50
```

## Registered Services

| Service / Contract          | Implementation              | Description                                                                                                 |
|-----------------------------|-----------------------------|-------------------------------------------------------------------------------------------------------------|
| **ProfilerStorage**         | **ProfilerStorage**         | Thread-safe in-memory ring buffer storing up to `%web_profiler.max_profiles%` request profiles              |
| **WebDebugToolbarRenderer** | **WebDebugToolbarRenderer** | Renders the bottom-docked HTML debug toolbar                                                                |
| **WebProfilerListener**     | **WebProfilerListener**     | Event subscriber recording request metrics, setting `X-Debug-Token` headers, and injecting the HTML toolbar |
| **ProfilerController**      | **ProfilerController**      | Exposes `/_profiler` and `/_profiler/{token}` JSON inspection endpoints                                     |
