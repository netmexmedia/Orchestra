# Orchestra.Component.DependencyInjection

A lightweight, Symfony-inspired dependency injection container with constructor autowiring, tagged iterators, lazy service locators, prioritized service decoration, parameters, and compiler passes.

## Dependencies
- `Orchestra.Contracts.Service`
- `Orchestra.Contracts.Messenger`
- `Orchestra.Contracts.Scheduler`

## Basic Usage

```csharp
var builder = new ContainerBuilder();

builder.SetParameter("app.name", "Orchestra");
builder.Register<IMailer, SmtpMailer>(ServiceLifetime.Singleton);
builder.ScanAssembly(typeof(Program).Assembly);

builder.Compile();

var mailer = builder.Get<IMailer>();
```

## Key Features & Extension Points
* Lifetimes: `ServiceLifetime.Singleton` (default) and `ServiceLifetime.Transient`.
* Autowiring: Resolves constructor dependencies automatically; supports `[Autowire(param: "...")]` and `[Autowire(env: "...")]`.
* Tagged Iterators: Inject sorted collections (`IEnumerable<T>`, `IReadOnlyList<T>`, `T[]`) or keyed dictionaries (`IReadOnlyDictionary<string, T>`) via `[TaggedIterator("tag.name", indexAttribute: "key", defaultIndexMethod: "...", defaultPriorityMethod: "...", exclude: [...])]`.
* Lazy Service Locators: Inject `IServiceLocator<T>` via `[AutowireLocator("tag.name")]` or `[AutowireLocator(typeof(TService))]` to instantiate keyed services lazily on .`Get(id)`.
* Environment Placeholders: Parameter strings formatted as `%env(VAR_NAME)%` resolve from environment variables at runtime.
* Prioritized Decoration & Aliasing: Use `Decorate<TService>(decorator, priority: 0)` to wrap services in descending priority order (highest priority wraps outermost) and `SetAlias(aliasType, targetType)` to map interfaces.
* Interface Autoconfiguration: Use `RegisterForAutoconfiguration<TInterface>().AddTag(...)` to automatically tag or configure all implementations of an interface.
* Compiler Passes: Implement `ICompilerPass` and register via `AddCompilerPass(...)` to inspect or modify `ServiceDefinition` entries during `Compile()`.
* Attribute Autoconfiguration: `ScanAssembly(...)` automatically applies `ServiceTagNames` (`Controller`, `EventListener`, `ConsoleCommand`, `MessageHandler`, `PeriodicTask`).

## Exceptions (`IDependencyInjectionException`)

| Exception                           | When Thrown                                                            |
|-------------------------------------|------------------------------------------------------------------------|
| `ServiceNotFoundException`          | Resolving or decorating an unregistered service type.                  |
| `ServiceCircularReferenceException` | A service directly or indirectly depends on itself.                    |
| `ParameterNotFoundException`        | Accessing an undefined container parameter.                            |
| `AutowireException`                 | A class lacks a public constructor or has an unresolvable parameter.   |
| `EnvVarNotFoundException`           | A required `%env(...)%` or `[Autowire(env: ...)]` variable is missing. |