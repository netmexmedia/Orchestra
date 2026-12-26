# Orchestra

A **Symfony-inspired, component-based full-stack web framework for .NET 10** built directly on **Kestrel**.

Orchestra brings Symfony's clean architectural boundaries, YAML-driven dependency injection, two-phase compiler passes, event-driven HTTP kernel, attribute routing, and plug-and-play bundles to modern C# and .NET 10.

## Key Features

* **4-Layer Decoupled Architecture:** 19 zero-dependency contracts, 22 standalone components, 3 framework bridges, and 7 plug-and-play bundles.
* **100% YAML-Driven & Interface-Overridable DI:** Bundles register defaults via embedded `Resources/config/*.yaml` and compiler passes, while application `config/services.yaml` and `ConfigureServices(...)` can override or decorate any core service.
* **Event-Driven HTTP Kernel on Kestrel:** Full `RequestEvent` -> `ControllerEvent` -> `ViewEvent` -> `ResponseEvent` -> `ExceptionEvent` lifecycle running directly on ASP.NET Core Kestrel.
* **Expressive Persistence & Templating:** Entity Framework Core bridge with `[Entity]`, `[Id]`, `[Column]`, `[MapEntity]`, migrations, fixtures, and Fluid Liquid templates.
* **Async Messenger & Scheduler:** Sync/async `IMessageBus`, recurring background tasks, `IMailer`, and multi-channel `INotifier`.
* **Developer Tooling:** Built-in `/_profiler` web debug toolbar and `make:*` CLI code generators.

## Architecture Overview

```text
Orchestra/
├── src/
│   ├── Contracts/    # 19 decoupled interfaces & attributes (zero implementation dependencies)
│   ├── Component/    # 22 standalone libraries (Routing, HttpKernel, DI, Security, Messenger, ...)
│   ├── Bridge/       # 3 integrations (EntityFrameworkCore, Fluid, Kestrel)
│   └── Bundle/       # 7 plug-and-play bundles (Framework, Security, EntityFramework, Fluid, Messenger, WebProfiler, Maker)
├── templates/
│   └── orchestra-skeleton/   # `dotnet new orchestra` starter project
├── tests/
│   └── Orchestra.Tests/      # Component & bundle unit/integration test suites
└── docs/                     # Architecture & bundle guides
```

## Quick Start

### 1. Install the Project Template
```bash
dotnet new install ./templates/orchestra-skeleton
dotnet new orchestra -n MyOrchestraApp
cd MyOrchestraApp
```

### 2. Run the Application & CLI
```bash
# Start the Kestrel web server
dotnet run

# Inspect routes and DI services
dotnet run -- debug:router
dotnet run -- debug:container

# Scaffold a controller or entity
dotnet run -- make:controller PostController
dotnet run -- make:entity Post
```


* **Guides:**
  * [Getting Started](docs/getting-started.md)
* **Architecture:**
  * [Directory Structure & 4-Layer Design](docs/architecture/directory-structure.md)
  * [Dependency Injection & Compiler Passes](docs/architecture/dependency-injection.md)
  * [HTTP Request Lifecycle](docs/architecture/request-lifecycle.md)
* **Bundles:**
  * [FrameworkBundle](docs/bundles/framework.md)
  * [SecurityBundle](docs/bundles/security.md)
  * [EntityFrameworkBundle](docs/bundles/entity-framework.md)
  * [FluidBundle](docs/bundles/fluid.md)
  * [MessengerBundle](docs/bundles/messenger.md)
  * [WebProfilerBundle](docs/bundles/web-profiler.md)
  * [MakerBundle](docs/bundles/maker.md)


## Running Tests
```bash
dotnet test
```