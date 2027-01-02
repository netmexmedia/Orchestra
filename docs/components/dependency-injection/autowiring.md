# Autowiring, Aliases & Autoconfiguration

## Constructor Autowiring & `[Autowire]`

`ContainerBuilder` automatically resolves constructor parameters by type, falling back to C# default parameter values when a service is not registered. Use `[Autowire]` to bind specific parameters, environment variables, or concrete implementations:

```csharp
public sealed class PaymentClient(
    [Autowire(service: typeof(RetryingHttpClient))] IHttpClient client,
    [Autowire(param: "%stripe.api_url%")] Uri baseUrl,
    [Autowire(env: "STRIPE_SECRET_KEY")] string apiKey)
{
    // ...
}
```

## Explicit Constructor Arguments

You can also bind arguments by index or append them on `ServiceDefinition`:

```csharp
builder.Register<PaymentClient>()
    .SetArgument(1, "%stripe.api_url%");
```

## Disambiguating Services with `[Target]`

When multiple implementations of an interface are registered, name each definition and select the desired one with `[Target]`:

```csharp
builder.Register<PrimaryCache>().Name = "primaryCache";
builder.Register<FallbackCache>().Name = "fallbackCache";

public sealed class CatalogRepository(
    [Target("primaryCache")] ICache cache)
{
    // ...
}
```

`[Target]` matches against `ServiceDefinition.Name`, `ImplementationType.Name`, or `ServiceType.Name` (case-insensitive).

## Service Aliases (`[AsAlias]` & `SetAlias`)

Expose a registered service under additional interface or base types:

```csharp
[AsAlias(typeof(IOrderReader))]
[AsAlias(typeof(IOrderWriter))]
public sealed class SqlOrderStore : IOrderReader, IOrderWriter
{
    // ...
}

builder.Register<SqlOrderStore>();
```

Or configure aliases imperatively before `Compile()`:

```csharp
builder.SetAlias(typeof(IOrderReader), typeof(SqlOrderStore));
```

## Autoconfiguration Rules & `[Autoconfigure]`

### Interface-Based Rules

Apply tags, lifetimes, or laziness automatically to any service implementing an interface:

```csharp
builder.RegisterForAutoconfiguration<IMessageHandler>()
    .AddTag("messenger.message_handler")
    .SetLifetime(ServiceLifetime.Scoped);
```

## Attribute-Based Autoconfiguration

Use `[Autoconfigure]` directly on a service class (`shared: false` sets `ServiceLifetime.Transient`):

```csharp
builder.RegisterAttributeForAutoconfiguration<CustomPluginAttribute>((def, attr) =>
{
    def.AddTag("app.plugin", new Dictionary<string, object?> { ["name"] = attr.Name });
});
```

Register custom attributes with `RegisterAttributeForAutoconfiguration<TAttribute>`:

```csharp
builder.RegisterAttributeForAutoconfiguration<CustomPluginAttribute>((def, attr) =>
{
    def.AddTag("app.plugin", new Dictionary<string, object?> { ["name"] = attr.Name });
});
```