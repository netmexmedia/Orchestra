# FluidBundle Guide
**FluidBundle** integrates the **Fluid** Liquid templating engine into Orchestra, enabling server-side HTML rendering via `AbstractController.RenderAsync(...)` or `[Template]` controller attributes with built-in translation and asset helpers.
## Table of Contents
- [Configuration](#configuration)
- [Rendering Templates from a Controller](#rendering-templates-from-a-controller)
- [Using the [Template] Attribute](#using-the-template-attribute)
- [Overriding FluidRenderer](#overriding-fluidrenderer)

---

## Configuration
Enable `FluidBundle` in `config/bundles.yaml`:
```yaml
bundles:
  Orchestra.Bundle.FrameworkBundle.FrameworkBundle: [all]
  Orchestra.Bundle.FluidBundle.FluidBundle: [all]
```
Configure the templates root directory in `config/packages/fluid.yaml`:
```yaml
fluid:
  default_path: templates
```
Relative paths are resolved against `%kernel.project_dir%`.

## Rendering Templates from a Controller
Extend `AbstractController` and call `RenderAsync(templatePath, model)`:
```csharp
using Orchestra.Bundle.FrameworkBundle.Controller;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.Routing.Attribute;

namespace App.Controller;

public sealed class HomeController : AbstractController
{
    [Route("/", Name = "home", Methods = ["GET"])]
    public Task<Response> Index()
    {
        return RenderAsync("home/index.liquid", new
        {
            Title = "Welcome to Orchestra",
            Items = new[] { "Routing", "DI Container", "Fluid Templates" }
        });
    }
}
```

## Using the `[Template]` Attribute
`FluidTemplateListener` automatically renders a `.liquid` template when a controller action returns a view model decorated with `[Template("...")]`:
```csharp
using Orchestra.Bridge.Fluid;
using Orchestra.Bundle.FrameworkBundle.Controller;
using Orchestra.Component.Routing.Attribute;

namespace App.Controller;

public sealed class ProfileController : AbstractController
{
    [Route("/profile", Name = "profile_show", Methods = ["GET"])]
    [Template("profile/show.liquid")]
    public object Show() => new { Username = "alice" };
}
```

## Overriding `FluidRenderer`
Replace or decorate `FluidRenderer` in `config/services.yaml` to customize template options or filters:
```yaml
services:
  App.Templating.CustomFluidRenderer:
    class: App.Templating.CustomFluidRenderer

  Orchestra.Bridge.Fluid.FluidRenderer: '@App.Templating.CustomFluidRenderer'
```