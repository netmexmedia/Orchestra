# Compiler Passes & Service Decoration

## Service Decoration (`[AsDecorator]` & `Decorate`)

Wrap an existing service registration without modifying callers. Decorators are applied in ascending `Priority` order (the highest priority ends up as the outermost wrapper):

```csharp
public interface IUserRepository
{
    User? Find(Guid id);
}

public sealed class SqlUserRepository : IUserRepository
{
    public User? Find(Guid id) => /* query database */;
}

[AsDecorator(typeof(IUserRepository), priority: 10)]
public sealed class CachingUserRepository(IUserRepository inner, ICache cache) : IUserRepository
{
    public User? Find(Guid id) => cache.GetOrCreate(\$"user:{id}", () => inner.Find(id));
}

[AsDecorator(typeof(IUserRepository), priority: 20)]
public sealed class LoggingUserRepository(IUserRepository inner, ILogger logger) : IUserRepository
{
    public User? Find(Guid id)
    {
        logger.Log(\$"Fetching user {id}");
        return inner.Find(id);
    }
}
```

## Phased Compiler Passes (`ICompilerPass`)

Implement `ICompilerPass` to inspect tags, wire collections, or rewrite ServiceDefinition metadata before compile-time validation runs:

```csharp
public sealed class RegisterHandlersPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        var handlers = builder.FindTaggedServiceIds("app.handler")
            .OrderByDescending(x => x.Tag.GetAttribute("priority", 0))
            .Select(x => x.Definition.ServiceType)
            .ToArray();

        builder.Register<HandlerRegistry>()
            .SetArgument(0, handlers);
    }
}

builder.AddCompilerPass(
    new RegisterHandlersPass(),
    phase: PassConfigType.BeforeOptimization,
    priority: 10);
```

## Execution Phases (`PassConfigType`)
1. `PassConfigType.BeforeOptimization` (`0`)
2. `PassConfigType.Optimization` (`1`)
3. `PassConfigType.BeforeRemoving` (`2`)

Within each phase, passes execute in descending `Priority` order, breaking ties by registration order.

## Built-In Validation Passes

At the end of `ContainerBuilder.Compile()`, two built-in passes always run:

* ValidateScopesPass: Verifies that no `Singleton` (or singleton decorator) captures a `Scoped` dependency directly, via `[Target]`, or via `[TaggedIterator]`, throwing `CaptiveDependencyException` at boot rather than failing mid-request.
* `CheckCircularReferencesPass`: Detects dependency cycles across services and decorators, throwing `ServiceCircularReferenceException` with the full cycle path.

---