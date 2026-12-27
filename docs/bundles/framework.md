# FrameworkBundle Guide

**FrameworkBundle** is the foundation of every Orchestra application. It boots `OrchestraKernel`, connects Orchestra to ASP.NET Core Kestrel, and wires routing, HTTP lifecycle events, argument resolvers, translation, validation, and serialization.

## Table of Contents

- [Configuration](#configuration)
- [Booting Orchestra on Kestrel](#booting-orchestra-on-kestrel)
- [Controllers & Routing](#controllers--routing)
- [Event Listeners & Subscribers](#event-listeners--subscribers)
- [Custom Argument Value Resolvers](#custom-argument-value-resolvers)
- [Overriding Core Services](#overriding-core-services)

---

## Configuration

Enable `FrameworkBundle` in `config/bundles.yaml`:

```yaml
bundles:
  Orchestra.Bundle.FrameworkBundle.FrameworkBundle: [all]
```

Configure framework paths and locale settings in `config/packages/framework.yaml`:

```yaml
framework:
  secret: '%env(APP_SECRET)%'
  default_locale: en
  translations_path: translations
  assets_path: assets
  cors:
    enabled: true
    allowed_origins:
      - 'https://example.com'
    allowed_methods: [GET, POST, PUT, PATCH, DELETE, OPTIONS]
    allowed_headers: [Content-Type, Authorization]
    exposed_headers: [X-Total-Count]
    allow_credentials: true
    max_age: 3600
    path_prefix: /api
```

## Booting Orchestra on Kestrel
Wire `OrchestraKernel` directly into ASP.NET Core's `WebApplication` in `Program.cs`:

```csharp
using Orchestra.Bundle.FrameworkBundle;

var builder = WebApplication.CreateBuilder(args);

var kernel = new OrchestraKernel()
    .LoadDotEnv(builder.Environment.ContentRootPath)
    .SetProjectDirectory(builder.Environment.ContentRootPath)
    .SetEnvironment(builder.Environment.EnvironmentName);

builder.AddOrchestraWorker(kernel);

var app = builder.Build();
app.UseOrchestra(kernel, debug: app.Environment.IsDevelopment());
app.Run();
```

## Controllers & Routing
Extend `AbstractController` and decorate actions with `[Route]` (or define routes in `config/routes.yaml`):

```csharp
using Orchestra.Bundle.FrameworkBundle.Controller;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Attribute;
using Orchestra.Component.Routing.Attribute;

namespace App.Controller;

[Route("/items")]
public sealed class ItemController : AbstractController
{
    [Route("/{id}", Name = "item_show", Methods = ["GET"], Requirements = ["id=\\d+"])]
    public Response Show(int id, [MapQueryParameter] string filter = "all")
        => Json(new { id, filter });

    [Route("/{id}/export", Name = "item_export", Methods = ["GET"])]
    public Response Export(int id)
        => File("exports/item-id.json", "item-{id}.json");
}
```

Inspect all active routes from the CLI:

```bash
dotnet run -- debug:router
dotnet run -- debug:container --tags
```

## Event Listeners & Subscribers
### Event Subscriber (`kernel.event_subscriber`)
Implement `IEventSubscriber` and tag the service in `config/services.yaml`:

```csharp
using Orchestra.Component.EventDispatcher;
using Orchestra.Component.HttpKernel.Event;

namespace App.EventSubscriber;

public sealed class ResponseHeaderSubscriber : IEventSubscriber
{
    public IEnumerable<EventSubscription> GetSubscribedEvents()
    {
        yield return EventSubscription.For<ResponseEvent>(OnKernelResponse, priority: 0);
    }

    public void OnKernelResponse(ResponseEvent @event)
        => @event.Response.Headers.Set("X-Powered-By", "Orchestra");
}
```
```yaml
services:
  App.EventSubscriber.ResponseHeaderSubscriber:
    class: App.EventSubscriber.ResponseHeaderSubscriber
    tags:
      - kernel.event_subscriber
```


### Event Listener (kernel.event_listener)
```yaml
services:
  App.EventListener.AuditListener:
    class: App.EventListener.AuditListener
    tags:
      - { name: kernel.event_listener, method: OnRequestAsync, priority: 50 }
```

### Custom Argument Value Resolvers
Implement `IArgumentValueResolver` and register it with `controller.argument_value_resolver`:
```yaml
services:
  App.Http.TenantValueResolver:
    class: App.Http.TenantValueResolver
    tags:
      - { name: controller.argument_value_resolver, priority: 75 }
```

## Overriding Core Services
Every contract registered by `FrameworkBundle` can be replaced or decorated in `config/services.yaml`:
```yaml
services:
  App.Http.TenantValueResolver:
    class: App.Http.TenantValueResolver
    tags:
      - { name: controller.argument_value_resolver, priority: 75 }
```