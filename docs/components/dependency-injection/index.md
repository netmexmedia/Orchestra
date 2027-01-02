# DependencyInjection Component

`Orchestra.Component.DependencyInjection` is Orchestra's inversion-of-control container, modeled on Symfony's `DependencyInjection` and `ServiceContracts` packages. It manages service instantiation, lifetimes, parameter interpolation, decorators, tags, and compile-time graph validation.

## Topics
* [Autowiring, Aliases & Autoconfiguration](autowiring.md)
* [Tagged Iterators, Service Locators & Subscribers](tags-and-locators.md)
* [Compiler Passes & Service Decoration](compilation-and-decorators.md)

## Installation & Project References
* **Application / Bundle Layer:** Reference `Orchestra.Component.DependencyInjection` (which transitively includes `Orchestra.Contracts.Service`).
* **Reusable Library / Component Layer:** Reference only `Orchestra.Contracts.Service` to annotate services with attributes (`[Autoconfigure]`, `[AsDecorator]`, `[AsAlias]`, `[Autowire]`) or implement `IResettable` and `IServiceSubscriber`.

## Quick Start

```csharp
using Orchestra.Component.DependencyInjection;
using Orchestra.Contracts.Service;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

public sealed class OrderService(
    IClock clock,
    [Autowire(param: "%app.currency%")] string currency)
{
    public string CreateReceipt() => \$"{clock.UtcNow:O} ({currency})";
}

var builder = new ContainerBuilder();
builder.SetParameter("app.currency", "EUR");
builder.Register<IClock, SystemClock>(ServiceLifetime.Singleton);
builder.Register<OrderService>(ServiceLifetime.Scoped);
builder.Compile();

using var scope = builder.CreateScope();
var orders = scope.ServiceProvider.Get<OrderService>();
Console.WriteLine(orders.CreateReceipt());
```

## Service Lifetimes
* **`ServiceLifetime.Singleton`** (default) : one shared instance for the lifetime of the root `ContainerBuilder`.
* **`ServiceLifetime.Scoped`** : one instance per `IServiceScope`, disposed automatically in LIFO order when the scope ends.
* **`ServiceLifetime.Transient`** : a new instance every time the service is requested.

## Parameters & Environment Variables

Store typed or interpolated configuration values in `ContainerBuilder` and inject them via `[Autowire]`:

```csharp
builder.SetParameter("db.host", "localhost");
builder.SetParameter("db.port", 5432);
builder.SetParameter("db.dsn", "Host=%db.host%;Port=%db.port%");

public sealed class DatabaseConfig(
    [Autowire(param: "%db.dsn%")] string dsn,
    [Autowire(env: "DB_PASSWORD")] string password = "dev-password");
```

* Use `%%` inside a parameter string to emit a literal `%` character.
* Parameter values convert automatically to primitives, `Guid`, `TimeSpan`, `DateOnly`, `TimeOnly`, `DateTime`, `DateTimeOffset`, `Uri`, `Enum`, and `bool` (`1`, `yes`, `on`, `true`).
* After `Compile()`, parameters are frozen into a `FrozenParameterBag`.

## Exception Handling & Troubleshooting

All component exceptions implement `IDependencyInjectionException`:

| Exception                             | Cause                                                                                                                              | Resolution                                                                                          |
|---------------------------------------|------------------------------------------------------------------------------------------------------------------------------------|-----------------------------------------------------------------------------------------------------|
| `ServiceNotFoundException`            | Requested service or locator key is not registered.                                                                                | Register the service on `ContainerBuilder` or mark the subscriber entry `Nullable`: `true`.         |
| `CaptiveDependencyException`          | A `Singleton` depends on a `Scoped` service, or a `Scoped` service is resolved from the root container.                            | Resolve from `builder.CreateScope()`, inject `IServiceScopeFactory`, or make the consumer `Scoped`. |
| `ServiceCircularReferenceException`   | Two or more services form a dependency cycle (`A` -> `B` -> `A`).                                                                  | Break the cycle using `IServiceLocator<T>`, `IServiceSubscriber`, or an event/mediator abstraction. |
| `ParameterNotFoundException`          | `%param%` placeholder references an undefined parameter.                                                                           | Call `builder.SetParameter("param", value)` before `Compile()`.                                     |
| `ParameterCircularReferenceException` | Parameter placeholders reference each other in a loop (`%a%` -> `%b%` -> `%a%`).                                                   | Remove the recursive placeholder reference.                                                         |
| `EnvVarNotFoundException`             | `%env(VAR)%` or `[Autowire(env: "VAR")]` has no value and no default parameter value.                                              | Set the environment variable or provide a C# default value on the constructor parameter.            |
| `AutowireException`                   | Target class lacks a public constructor, has an unregistered parameter, or uses an unsupported `[TaggedIterator]` collection type. | Register the missing dependency or expose a public constructor.                                     |