# Dependency Injection & Compiler Passes

Orchestra uses a **two-phase dependency injection container** (`ContainerBuilder`) driven by YAML definitions, environment-aware package configs, and `ICompilerPass` hooks.

## Boot & Compilation Lifecycle

When `OrchestraKernel.Boot()` runs, services are assembled in a deterministic order so application code can always override bundle defaults:

1. **Kernel Parameters:** Sets `kernel.project_dir`, `kernel.config_dir`, `kernel.environment`, and `kernel.debug`.
2. **Bundle Discovery:** `BundlesYamlLoader` reads `config/bundles.yaml` and filters bundles matching the active `APP_ENV`.
3. **Bundle `Build()` Phase:** For each active bundle, `PackageConfigLoader` merges `config/packages/<alias>.yaml` with `config/packages/<env>/<alias>.yaml`, invokes `<Name>Extension.Load(...)` to load embedded `Resources/config/*.yaml` services, and registers bundle `ICompilerPass` instances.
4. **Application Overrides:** `YamlServiceLoader` loads `config/services.yaml` and `config/services_<env>.yaml`, followed by any `kernel.ConfigureServices(...)` callbacks.
5. **Container Compilation (`ContainerBuilder.Compile()`):** Executes all registered `ICompilerPass` implementations (`RegisterRoutesPass`, `RegisterListenersPass`, `RegisterSubscribersPass`, `RegisterArgumentResolversPass`, `RegisterCommandsPass`, `RegisterAuthenticatorsPass`, `RegisterMessageHandlersPass`, `RegisterScheduledTasksPass`, `RegisterEntityFrameworkToolsPass`).
6. **Bundle `Boot()` Phase:** Invokes `IOrchestraBundle.Boot(IOrchestraContainer)` for runtime hooks (such as registering `is_granted()` on `IExpressionLanguage`).

## Overriding & Decorating Services

### Replacing a Service in `config/services.yaml`

```yaml
services:
  App.Http.CustomHttpKernel:
    class: App.Http.CustomHttpKernel

  Orchestra.Contracts.HttpKernel.IHttpKernel: '@App.Http.CustomHttpKernel'
```

## Decorating an Existing Service
```csharp
kernel.ConfigureServices(container =>
{
    container.Decorate<IMailer>((inner, _) => new LoggingMailerDecorator(inner));
});
```