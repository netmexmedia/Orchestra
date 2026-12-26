# Getting Started

This guide walks through creating a new Orchestra application, configuring bundles, building your first controller and template, and running CLI commands.

## Prerequisites

* [.NET 10 SDK](https://microsoft.com)

## Creating a New Application

Install the skeleton template from the repository and scaffold a new project:

```bash
dotnet new install ./templates/orchestra-skeleton
dotnet new orchestra -n BlogApp
cd BlogApp
```

## Project Layout
```text
BlogApp/
├── assets/                 # CSS & JS assets managed by AssetMapper
├── config/
│   ├── packages/           # Per-bundle YAML configuration
│   │   ├── entity_framework.yaml
│   │   ├── fluid.yaml
│   │   ├── framework.yaml
│   │   ├── maker.yaml
│   │   ├── messenger.yaml
│   │   ├── security.yaml
│   │   └── web_profiler.yaml
│   ├── bundles.yaml        # Enabled bundles per environment
│   ├── routes.yaml         # Optional YAML route definitions
│   └── services.yaml       # Application services & overrides
├── migrations/             # Generated AbstractMigration classes
├── src/
│   ├── Controller/
│   ├── Entity/
│   ├── Repository/
│   └── Kernel.cs           # OrchestraKernel configuration
├── templates/              # Fluid (.html / .liquid) templates
├── translations/           # JSON translation catalogs (messages.en.json)
├── var/                    # SQLite database, cache, and logs
├── .env                    # Environment variables (APP_ENV, DATABASE_URL, MAILER_DSN)
├── BlogApp.csproj
└── Program.cs              # Kestrel entry point & CLI dispatcher
```

## Creating a Controller & View
Generate a controller using `MakerBundle` or create one in `src/Controller/`:
```csharp
using Orchestra.Bridge.Fluid;
using Orchestra.Bundle.FrameworkBundle.Controller;
using Orchestra.Component.Routing.Attribute;
using Orchestra.Contracts.Service;

namespace BlogApp.Controller;

[AsController]
public sealed class GreetingController : AbstractController
{
    [Route("/hello/{name}", name: "app_hello", methods: ["GET"])]
    [Template("greeting/hello.html")]
    public object Hello(string name) => new
    {
        name
    };
}
```
Create `templates/greeting/hello.html`:
```html
<!DOCTYPE html>
<html>
<body>
    <h1>Hello, {{ name }}!</h1>
</body>
</html>
```

Run `dotnet run` and visit `http://localhost:5000/hello/Orchestra`. In `dev` mode, the Web Debug Toolbar appears automatically at the bottom of the page.