# Directory Structure & 4-Layer Design

Orchestra enforces strict unidirectional dependencies across four architectural layers, modeled directly on Symfony's repository layout.

## The 4 Layers

```text
Contracts  <──  Component  <──  Bridge  <──  Bundle
```
1. `src/Contracts/` (19 Projects)
   Pure interfaces, records, and attributes (`IHttpKernel`, `IEventDispatcher`, `IMessageBus`, `IUser`, `ISerializer`, `IValidator`, etc.) with **zero external or implementation dependencies**.
2. `src/Component/` (22 Projects)
   Standalone, reusable libraries (`HttpFoundation`, `Routing`, `HttpKernel`, `DependencyInjection`, `Config`, `Security`, `Serializer`, `Validator`, `Translation`, `AssetMapper`, `EventDispatcher`, `ExpressionLanguage`, `Console`, `Messenger`, `Scheduler`, `Mailer`, `Notifier`, `Lock`, `Broadcast`, `Webhook`, `Workflow`, `Clock`). Components depend only on `Contracts` (and minimal sibling contracts), never on bundles or ASP.NET Core hosting.
3. `src/Bridge/` (3 Projects)
   Adapters connecting Orchestra components to external ecosystems:
    * `Orchestra.Bridge.EntityFrameworkCore` : EF Core `OrchestraEntityManager`, `[Entity]`/`[Column]`/`[MapEntity]` mapping, migrations, and fixtures.
    * `Orchestra.Bridge.Fluid` : Fluid Liquid template renderer and `[Template]` view listener.
    * `Orchestra.Bridge.Kestrel` : `Request` / `Response` translation between ASP.NET Core `HttpContext` and `HttpFoundation`.
4. `src/Bundle/` (7 Projects)
   Plug-and-play integration bundles (`FrameworkBundle`, `SecurityBundle`, `EntityFrameworkBundle`, `FluidBundle`, `MessengerBundle`, `WebProfilerBundle`, `MakerBundle`) that wire components and bridges into `ContainerBuilder` via YAML and compiler passes.

## Standardized Bundle Layout
Every bundle follows the same internal directory structure:
```text
<Name>Bundle/
├── Command/                   # CLI commands ([AsCommand])
├── Controller/                # Built-in HTTP controllers ([AsController])
├── DependencyInjection/
│   ├── Compiler/              # ICompilerPass implementations (*Pass.cs)
│   ├── <Name>Extension.cs     # BundleExtension subclass loading config & YAML
│   └── <Name>Parameters.cs    # Parameter & config key constants
├── EventListener/             # Kernel event listeners & subscribers
├── Resources/
│   └── config/
│       └── <alias>.yaml       # Embedded default service definitions
└── <Name>Bundle.cs            # IOrchestraBundle entry point
```

