# Orchestra

A **Symfony-inspired, component-based full-stack web framework for .NET 10** built directly on **Kestrel**.

Orchestra brings Symfony's clean architectural boundaries, YAML-driven dependency injection, two-phase compiler passes, event-driven HTTP kernel, attribute routing, and plug-and-play bundles to modern C# and .NET 10.

## Key Features

* **4-Layer Decoupled Architecture:** 19 zero-dependency contracts, 22 standalone components, 3 framework bridges, and 7 plug-and-play bundles published on NuGet.
* **100% YAML-Driven & Schema-Validated DI:** Bundles validate configuration via `IConfiguration` + `TreeBuilder`, register defaults via embedded `Resources/config/*.yaml`, and support `[TaggedIterator]`, `[AutowireLocator]`, autoconfiguration, and service decoration.
* **Event-Driven HTTP Kernel on Kestrel:** Full `RequestEvent` -> `ControllerEvent` -> `ViewEvent` -> `ResponseEvent` -> `ExceptionEvent` lifecycle with `RequestStack` sub-requests, `CorsListener`, `[MapRequestPayload]`, `[MapQueryParameter]`, and streaming responses (`BinaryFileResponse`, `StreamedResponse`).
* **Full-Stack Security & Authorization:** PBKDF2 password hashing with automatic rehashing, JSON/Form/AccessToken authenticators, `Voter<TSubject>`, `AccessDecisionManager`, subject-aware `[IsGranted]`, and session CSRF tokens (`[ValidateCsrfToken]`).
* **Expressive Persistence & Templating:** Entity Framework Core bridge with `[Entity]`, `[ManyToOne]`, `[OneToMany]`, `[OneToOne]`, `[ManyToMany]`, `EntityRepository<T>`, `[MapEntity]`, migrations, fixtures, and Fluid Liquid templates (`path`, `csrf_token`, `is_granted`, `trans`, `asset`, and `app` globals).
* **Async Messenger & Scheduler:** `Envelope` & `IStamp` metadata, `IMiddleware` pipelines, `MultiplierRetryStrategy`, dead-letter `IFailedMessageTransport`, recurring background tasks, `IMailer`, and multi-channel `INotifier`.
* **Developer Tooling:** Multi-panel `/_profiler` HTML dashboard, web debug toolbar, and `make:*` CLI code generators (`make:entity`, `make:crud`, `make:controller`, `make:command`, `make:voter`, `make:authenticator`, `make:message`, `make:validator`).

## Architecture Overview

```text
Orchestra/
├── src/
│   ├── Contracts/          # 19 decoupled interfaces & attributes (zero implementation dependencies)
│   ├── Component/          # 22 standalone libraries (Routing, HttpKernel, DI, Security, Messenger, ...)
│   ├── Bridge/             # 3 integrations (EntityFrameworkCore, Fluid, Kestrel)
│   └── Bundle/             # 7 plug-and-play bundles (Framework, Security, EntityFramework, Fluid, Messenger, WebProfiler, Maker)
├── Orchestra.Template/
│   └── orchestra-skeleton/ # `dotnet new orchestra` NuGet project template (`Orchestra.Templates`)
├── tests/
│   └── Orchestra.Tests/    # Component, bridge & bundle unit/integration test suites
└── docs/                   # Architecture & bundle guides
```

## Quick Start

### 1. Install the Project Template
```bash
dotnet new install Orchestra.Templates
```

### 2. Create a New Application
```bash
# Minimal API skeleton
dotnet new orchestra -n MyOrchestraApp

# Full-stack web application (Fluid, Security, EntityFrameworkCore, Messenger, WebProfiler, Maker)
dotnet new orchestra --webapp -n MyOrchestraApp

cd MyOrchestraApp
```

### 3. Run the Application & CLI
```bash
# Start the Kestrel web server (http://localhost:5000)
dotnet run

# Inspect routes and DI services
dotnet run -- debug:router
dotnet run -- debug:container --tags

# Scaffold entities, controllers, voters, or messages
dotnet run -- make:entity Post
dotnet run -- make:crud Post
dotnet run -- make:voter PostVoter Post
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