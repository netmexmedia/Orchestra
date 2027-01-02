# Tagged Iterators, Service Locators & Subscribers

## Injecting Tagged Collections (`[TaggedIterator]`)

Tag services via `ServiceDefinition.AddTag(...)`, `AutoconfigurationRule`, or `[Autoconfigure]`, then inject all matching services ordered by priority (descending):

```csharp
public interface IExportFormatter
{
    static string GetFormat() => "csv";
    static int GetPriority() => 10;
    void Write(Stream output);
}

public sealed class ExportPipeline(
    [TaggedIterator("app.formatter", defaultPriorityMethod: "GetPriority")]
    IEnumerable<IExportFormatter> orderedFormatters,
    [TaggedIterator("app.formatter", defaultIndexMethod: "GetFormat", defaultPriorityMethod: "GetPriority")]
    IReadOnlyDictionary<string, IExportFormatter> formattersByKey)
{
    // ...
}
```

* Injecting `IEnumerable<T>` resolves services lazily on enumeration.
* Injecting `IReadOnlyList<T>`, `T[]`, or `IReadOnlyDictionary<string, T>` materializes instances during injection.
* Use `exclude: ["Namespace.ExcludedType"]` to omit specific implementations from an iterator.

## Lazy Keyed Resolution (`[AutowireLocator]`)

When a consumer only needs one service at runtime based on a dynamic key, inject `IServiceLocator<T>` instead of instantiating every candidate:

```csharp
public sealed class NotificationRouter(
    [AutowireLocator("notifier.transport", defaultIndexMethod: "GetTransportName")]
    IServiceLocator<ITransport> transports)
{
    public ITransport GetTransport(string name)
    {
        if (!transports.Has(name))
            throw new InvalidOperationException(\$"Unsupported transport: {name}");

        return transports.Get(name);
    }
}
```

You can also create a locator over all registrations assignable to a service type without a tag:

```csharp
public sealed class PluginHost(
    [AutowireLocator(typeof(IPlugin), defaultIndexMethod: "GetId")]
    IServiceLocator<IPlugin> plugins);
```

## Narrow Dependencies (`IServiceSubscriber`)

Implement `IServiceSubscriber` when a class needs heterogeneous, on-demand dependencies without taking a dependency on the full `IOrchestraContainer`:

```csharp
public sealed class MaintenanceRunner(IServiceLocator<object> locator) : IServiceSubscriber
{
    public static IReadOnlyList<SubscribedService> GetSubscribedServices() =>
    [
        new("mailer", typeof(IMailer)),
        new("metrics", typeof(IMetricsCollector), Nullable: true)
    ];

    public void Run()
    {
        var mailer = (IMailer)locator.Get("mailer");
        var metrics = (IMetricsCollector?)locator.Get("metrics"); // null if unregistered
    }
}
```

## Resetting Stateful Services (`IResettable` & `ServicesResetter`)

Any service implementing `IResettable` is automatically tagged with `kernel.reset` during compilation. ContainerBuilder.Compile() registers `ServicesResetter` (and aliases `IResettable` to it) so HTTP kernels and background workers can reset stateful singletons between requests or jobs:

```csharp
public sealed class RequestContextCache : IResettable
{
    private readonly Dictionary<string, object> _items = new();
    public void Reset() => _items.Clear();
}

// Between requests or messages:
container.Get<IResettable>().Reset();
```