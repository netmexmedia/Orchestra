# FluidBundle

Symfony-inspired templating integration bundle for **Orchestra**, wrapping the **Fluid** Liquid template engine (`FluidRenderer`), `[Template]` view rendering, translation (`trans`) and asset (`asset`) template helpers.

## Directory Structure

```text
FluidBundle/
├── DependencyInjection/
│   ├── FluidExtension.cs
│   ├── FluidOptions.cs
│   └── FluidParameters.cs
├── Resources/
│   └── config/
│       └── fluid.yaml
└── FluidBundle.cs
```

## Configuration
Configure the templates directory in `config/packages/fluid.yaml` (validated automatically against `FluidConfiguration`):

```yaml
fluid:
  default_path: templates
```

## Registered Services

| Service / Contract        | Implementation            | Description                                                                                               |
|---------------------------|---------------------------|-----------------------------------------------------------------------------------------------------------|
| **FluidRenderer**         | **FluidRenderer**         | Renders `.liquid` templates from `%fluid.default_path%` with `ITranslator` and `IAssetMapper` integration |
| **FluidTemplateListener** | **FluidTemplateListener** | Event subscriber rendering controller return values decorated with `[Template]`                           |
| **FluidOptions**          | **FluidOptions**          | Resolved template path and debug settings                                                                 |

## Service Tags
* **kernel.event_subscriber** : Registers `FluidTemplateListener` into `EventDispatcher` during container compilation.