# Orchestra

A Symfony-inspired, component-based full-stack web framework for .NET 10 built directly on Kestrel.

Orchestra brings Symfony's architecture, developer experience, and decoupled component ecosystem to C# organizing everything into clean, interchangeable layers (`Contracts`, `Component`, `Bridge`, and `Bundle`) with auto-wiring dependency injection, attribute routing, Doctrine-style EF Core persistence, Twig/Fluid templates, async messaging, and a built-in Web Debug Toolbar.

---

```text
Orchestra/
├── src/
│   ├── Contracts/     # Decoupled interfaces & attributes (zero implementation dependencies)
│   ├── Component/     # Standalone libraries (HttpFoundation, Routing, HttpKernel, DI, Security, Messenger, etc.)
│   ├── Bridge/        # Third-party integrations (Kestrel, EntityFrameworkCore, Fluid)
│   └── Bundle/        # Plug-and-play framework modules (Framework, Security, Doctrine, Fluid, Messenger, WebProfiler, Maker)
├── templates/         # Project skeleton template (dotnet new orchestra)
├── tests/             # xUnit & in-memory KernelBrowser test suite
└── docs/              # Full documentation guides
```
## Quick Example

---

```csharp
using Orchestra.Bridge.Fluid;
using Orchestra.Bundle.FrameworkBundle.Controller;
using Orchestra.Component.Routing;
using Orchestra.Contracts.Service;

namespace App.Controller;

[AsController]
public class HomeController : AbstractController
{
    [Route("/", methods: ["GET"])]
    [Template("home/index.html")]
    public object Index() => new
    {
        title = "Welcome to Orchestra",
        flashes = Session.ConsumeFlashes()
    };
}
```

---


## Included Ecosystem

----

* **HTTP & Routing:** ``HttpFoundation`` (``Request``, ``Response``, cookie sessions, flash messages, uploads), regex ``[Route]`` matching, ``HttpKernel`` lifecycle, ``ArgumentResolver``, ``[Cache]`` (``ETag``), and ``[RateLimit]``.
* **Container & Config:** Auto-wiring ``ContainerBuilder`` with service tags, ``ICompilerPass``, ``.env`` & ``[Autowire]``, ``Decorate`` / ``TryRegister`` overrides, and YAML configuration (``config/packages/*.yaml`` & ``config/services.yaml``).
* **Data & Views:** Doctrine-style ``[Entity]`` / ``[Column]`` mapping on EF Core, automatic ``[MapEntity]`` route resolution, SQL migrations (``doctrine:migrations:*``), fixtures, Fluid HTML templates (``| trans``, ``| asset``), and ``AssetMapper``.
* **Security & Expressions:** ``FirewallListener``, stateful ``SessionAuthenticator``, custom ``IAuthenticator`` token guards, ``[CurrentUser]``, ``[IsGranted]``, and ``ExpressionLanguage``.
* **Async & Real-Time:** Sync/async ``MessageBus`` (``[AsMessageHandler]``), ``[AsPeriodicTask]`` scheduler, ``MAILER_DSN`` mailer, multi-channel ``Notifier``, ``Workflow`` state machines, ``Lock``, ``Mercure`` SSE (``/.well-known/mercure``), and HMAC ``Webhook`` events.
* **Developer Tooling:** CLI runner with ``OrchestraStyle`` (``debug:router``, ``debug:container``, ``debug:scheduler``), ``WebProfilerBundle`` debug toolbar, ``MakerBundle`` (``make:entity``, ``make:crud``, ``make:controller``, ``make:command``), and in-memory ``KernelBrowser`` tests.

## Building & Testing from Source

---

```powershell
# Build the solution
dotnet build

# Run the xUnit test suite
dotnet test
```

## License
MIT
