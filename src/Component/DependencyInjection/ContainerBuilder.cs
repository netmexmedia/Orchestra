using System.Collections.Immutable;
using System.Reflection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.DependencyInjection.Exception;
using Orchestra.Component.DependencyInjection.ParameterBag;
using Orchestra.Component.DependencyInjection.Scope;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.DependencyInjection;

public class ContainerBuilder : IOrchestraContainer, IServiceScopeFactory, IDisposable, IAsyncDisposable
{
    private sealed record DecoratorEntry(Type? DecoratorType, int Priority, int Order, Func<object, IOrchestraContainer, ImmutableStack<Type>, Type?, object> Factory);
    private sealed record CompilerPassEntry(PassConfigType Phase, int Priority, int Order, ICompilerPass Pass);
    private sealed record ResolutionFrame(ServiceScope? Scope, ImmutableStack<Type> Chain, Type? ActiveSingleton);

    private static readonly AsyncLocal<ResolutionFrame?> CurrentResolution = new();

    private readonly Dictionary<Type, ServiceDefinition> _definitions = new();
    private readonly Dictionary<Type, List<DecoratorEntry>> _decorators = new();
    private readonly List<AutoconfigurationRule> _autoconfigurationRules = [];
    private readonly List<Action<ServiceDefinition>> _attributeAutoconfigurators = [];
    private IParameterBag _parameterBag = new ParameterBag.ParameterBag();
    private readonly List<CompilerPassEntry> _compilerPasses = [];
    private readonly HashSet<ServiceDefinition> _autoconfiguredDefinitions = [];
    private readonly HashSet<Type> _attributeAliasesProcessed = [];
    private readonly HashSet<Type> _attributeDecoratorsProcessed = [];
    private readonly List<object> _rootDisposables = [];
    private readonly Lock _rootLock = new();
    private readonly Lock _compileLock = new();
    private readonly AutowireResolver _autowireResolver;

    private int _decoratorSequence;
    private int _passSequence;
    private bool _isCompiled;
    private int _disposed;

    public ContainerBuilder()
    {
        _autowireResolver = new AutowireResolver(this);
        RegisterDefaultContractAttributes();
    }

    public IReadOnlyDictionary<Type, ServiceDefinition> Definitions => _definitions;
    public IParameterBag ParameterBag => _parameterBag;
    public bool IsCompiled => _isCompiled;

    public bool HasParameter(string name) => _parameterBag.Has(name);

    public void SetParameter(string name, object? value)
    {
        ThrowIfCompiledOrDisposed();
        _parameterBag.Set(name, value);
    }

    public object? GetParameter(string name) => _parameterBag.Get(name);

    public AutoconfigurationRule RegisterForAutoconfiguration<TInterface>()
    {
        ThrowIfCompiledOrDisposed();
        var rule = new AutoconfigurationRule(typeof(TInterface));
        _autoconfigurationRules.Add(rule);
        return rule;
    }

    public void RegisterAttributeForAutoconfiguration<TAttribute>(
        Action<ServiceDefinition, TAttribute> configurator)
        where TAttribute : Attribute
    {
        ThrowIfCompiledOrDisposed();
        ArgumentNullException.ThrowIfNull(configurator);

        _attributeAutoconfigurators.Add(def =>
        {
            foreach (var attr in def.ImplementationType.GetCustomAttributes<TAttribute>(inherit: true))
            {
                configurator(def, attr);
            }
        });
    }

    public ServiceDefinition Register<TService, TImplementation>(ServiceLifetime lifetime = ServiceLifetime.Singleton)
        where TImplementation : class, TService
        => Register(typeof(TService), typeof(TImplementation), lifetime);

    public ServiceDefinition Register<TImplementation>(ServiceLifetime lifetime = ServiceLifetime.Singleton)
        where TImplementation : class
        => Register<TImplementation, TImplementation>(lifetime);

    public ServiceDefinition Register(
        Type serviceType,
        Type implementationType,
        ServiceLifetime lifetime = ServiceLifetime.Singleton)
    {
        ThrowIfCompiledOrDisposed();
        var def = new ServiceDefinition(serviceType, implementationType, lifetime);
        _definitions[serviceType] = def;
        return def;
    }

    public ServiceDefinition RegisterInstance<TService>(TService instance) where TService : notnull
    {
        ThrowIfCompiledOrDisposed();
        var def = new ServiceDefinition(typeof(TService), instance.GetType(), ServiceLifetime.Singleton)
        {
            Instance = instance
        };
        _definitions[typeof(TService)] = def;
        TrackRootDisposable(instance);
        return def;
    }

    public ServiceDefinition Register<TService>(
        Func<IOrchestraContainer, TService> factory,
        ServiceLifetime lifetime = ServiceLifetime.Singleton)
        where TService : class
    {
        ThrowIfCompiledOrDisposed();
        var def = new ServiceDefinition(typeof(TService), typeof(TService), lifetime)
        {
            Factory = c => factory(c)
        };
        _definitions[typeof(TService)] = def;
        return def;
    }

    public ServiceDefinition? TryRegister<TService, TImplementation>(ServiceLifetime lifetime = ServiceLifetime.Singleton)
        where TImplementation : class, TService
        => Has(typeof(TService)) ? null : Register<TService, TImplementation>(lifetime);

    public ServiceDefinition? TryRegister<TImplementation>(ServiceLifetime lifetime = ServiceLifetime.Singleton)
        where TImplementation : class
        => Has(typeof(TImplementation)) ? null : Register<TImplementation>(lifetime);

    public ServiceDefinition? TryRegister<TService>(
        Func<IOrchestraContainer, TService> factory,
        ServiceLifetime lifetime = ServiceLifetime.Singleton)
        where TService : class
        => Has(typeof(TService)) ? null : Register(factory, lifetime);

    public ServiceDefinition? TryRegisterInstance<TService>(TService instance) where TService : notnull
        => Has(typeof(TService)) ? null : RegisterInstance(instance);

    public void SetAlias(Type aliasType, Type targetType)
    {
        ThrowIfCompiledOrDisposed();
        var lifetime = _definitions.TryGetValue(targetType, out var targetDef)
            ? targetDef.Lifetime
            : ServiceLifetime.Singleton;

        _definitions[aliasType] = new ServiceDefinition(aliasType, targetType, lifetime)
        {
            Factory = c => c.Get(targetType)
        };
    }

    public void Decorate<TService>(Func<TService, IOrchestraContainer, TService> decorator, int priority = 0)
        where TService : class
    {
        ThrowIfCompiledOrDisposed();
        if (!_definitions.TryGetValue(typeof(TService), out var innerDef))
            throw new ServiceNotFoundException(typeof(TService), $"Cannot decorate \"{typeof(TService).FullName}\": service is not registered.");

        AddDecoratorEntry(typeof(TService), decoratorType: null, priority, (inner, container, _, _) => decorator((TService)inner, container));
        innerDef.Instance = null;
    }

    public void AddCompilerPass(
        ICompilerPass pass,
        PassConfigType phase = PassConfigType.BeforeOptimization,
        int priority = 0)
    {
        ThrowIfCompiledOrDisposed();
        ArgumentNullException.ThrowIfNull(pass);
        _compilerPasses.Add(new CompilerPassEntry(phase, priority, _passSequence++, pass));
    }

    public void ScanAssembly(Assembly assembly, Func<Type, bool>? filter = null)
    {
        ThrowIfCompiledOrDisposed();
        var types = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false });

        foreach (var type in types)
        {
            if (filter is not null && !filter(type))
                continue;

            if (!_definitions.ContainsKey(type))
            {
                var def = new ServiceDefinition(type, type, ServiceLifetime.Singleton);
                ApplyAutoconfiguration(def);
                _definitions[type] = def;
            }
        }
    }

    public IEnumerable<(ServiceDefinition Definition, ServiceTag Tag)> FindTaggedServiceIds(string tagName)
    {
        foreach (var def in _definitions.Values)
        {
            foreach (var tag in def.Tags.Where(t => string.Equals(t.Name, tagName, StringComparison.Ordinal)))
            {
                yield return (def, tag);
            }
        }
    }

    public void Compile()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (_isCompiled)
            return;

        lock (_compileLock)
        {
            if (_isCompiled)
                return;

            RegisterInstance<IOrchestraContainer>(this);
            RegisterInstance(this);
            RegisterInstance<IServiceScopeFactory>(this);

            ProcessDefinitionsAutoconfigurationAndAttributes();

            foreach (var pass in _compilerPasses
                         .OrderBy(p => p.Phase)
                         .ThenByDescending(p => p.Priority)
                         .ThenBy(p => p.Order)
                         .Select(p => p.Pass)
                         .ToList())
            {
                pass.Process(this);
            }

            ProcessDefinitionsAutoconfigurationAndAttributes();

            TryRegister<ServicesResetter>(ServiceLifetime.Singleton);
            if (_definitions.TryGetValue(typeof(ServicesResetter), out var resetterDef) && resetterDef.Factory is null)
            {
                resetterDef.Factory = _ => ServicesResetter.FromContainer(this);
                TryRegister<IResettable>(c => c.Get<ServicesResetter>(), ServiceLifetime.Singleton);
            }

            new ValidateScopesPass().Process(this);
            new CheckCircularReferencesPass().Process(this);

            _parameterBag = new FrozenParameterBag(_parameterBag.All);
            _isCompiled = true;
        }
    }

    public IServiceScope CreateScope()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        return new ServiceScope(this);
    }

    public bool Has(Type serviceType)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        return _definitions.ContainsKey(serviceType);
    }

    public T Get<T>() where T : notnull => (T)Get(typeof(T));

    public object Get(Type serviceType)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        var ambient = CurrentResolution.Value;
        return ResolveInScope(
            serviceType,
            ambient?.Scope,
            ambient?.Chain ?? ImmutableStack<Type>.Empty,
            ambient?.ActiveSingleton);
    }

    internal object ResolveIsolated(Type serviceType)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        var ambient = CurrentResolution.Value;
        return ResolveInScope(
            serviceType,
            ambient?.Scope,
            ImmutableStack<Type>.Empty,
            activeSingleton: null);
    }

    internal object ResolveFromScopeContainer(Type serviceType, ServiceScope scope)
    {
        var ambient = CurrentResolution.Value;
        return ResolveInScope(
            serviceType,
            scope,
            ambient?.Chain ?? ImmutableStack<Type>.Empty,
            ambient?.ActiveSingleton);
    }

    internal IEnumerable<Type> GetDirectConstructorDependencies(ServiceDefinition def)
        => _autowireResolver.GetDirectConstructorDependencies(def);

    internal IEnumerable<Type> GetDecoratorDependencies(Type decoratedServiceType)
    {
        if (!_decorators.TryGetValue(decoratedServiceType, out var entries))
            yield break;

        foreach (var entry in entries)
        {
            if (entry.DecoratorType is null)
                continue;

            foreach (var dep in _autowireResolver.GetDecoratorDependencies(entry.DecoratorType, decoratedServiceType))
                yield return dep;
        }
    }

    internal object ResolveInScope(
        Type serviceType,
        ServiceScope? scope,
        ImmutableStack<Type> resolutionChain,
        Type? activeSingleton)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);

        if (!_definitions.TryGetValue(serviceType, out var def))
            throw new ServiceNotFoundException(serviceType);

        if (def.Lifetime == ServiceLifetime.Scoped)
        {
            if (activeSingleton is not null)
                throw new CaptiveDependencyException(activeSingleton, serviceType);

            if (scope is null)
                throw new CaptiveDependencyException(serviceType);

            return scope.GetOrAddScoped(serviceType, () =>
                CreateInstance(def, scope, resolutionChain, activeSingleton: null));
        }

        if (def.Lifetime == ServiceLifetime.Singleton)
        {
            if (def.Instance is not null)
                return def.Instance;

            lock (def.SyncRoot)
            {
                if (def.Instance is not null)
                    return def.Instance;

                var instance = CreateInstance(def, scope: null, resolutionChain, activeSingleton: serviceType);
                def.Instance = instance;
                TrackRootDisposable(instance);
                return instance;
            }
        }

        var created = CreateInstance(def, scope, resolutionChain, activeSingleton);
        if (scope is not null)
            scope.TrackDisposable(created);
        else
            TrackRootDisposable(created);

        return created;
    }

    private object CreateInstance(
        ServiceDefinition def,
        ServiceScope? scope,
        ImmutableStack<Type> resolutionChain,
        Type? activeSingleton)
    {
        if (resolutionChain.Contains(def.ServiceType))
        {
            var cycle = resolutionChain.Reverse().Append(def.ServiceType).ToList();
            throw new ServiceCircularReferenceException(def.ServiceType, cycle);
        }

        var nextChain = resolutionChain.Push(def.ServiceType);
        IOrchestraContainer effectiveContainer = scope is not null ? scope : this;

        Func<IOrchestraContainer, object> factory = def.Factory is not null
            ? def.Factory
            : _ => _autowireResolver.AutoWire(def, scope, nextChain, activeSingleton);

        if (_decorators.TryGetValue(def.ServiceType, out var decorators) && decorators.Count > 0)
        {
            foreach (var entry in decorators.OrderBy(d => d.Priority).ThenBy(d => d.Order))
            {
                var currentFactory = factory;
                var decoratorFactory = entry.Factory;
                factory = c => decoratorFactory(currentFactory(c), c, nextChain, activeSingleton);
            }
        }

        var previousFrame = CurrentResolution.Value;
        CurrentResolution.Value = new ResolutionFrame(scope, nextChain, activeSingleton);
        try
        {
            return factory(effectiveContainer);
        }
        finally
        {
            CurrentResolution.Value = previousFrame;
        }
    }

    private void ProcessDefinitionsAutoconfigurationAndAttributes()
    {
        foreach (var def in _definitions.Values.ToList())
        {
            ApplyAutoconfiguration(def);
            ApplyClassAliases(def);
        }

        foreach (var def in _definitions.Values.ToList())
        {
            ApplyClassDecorators(def);
        }
    }

    private void RegisterDefaultContractAttributes()
    {
        RegisterForAutoconfiguration<IResettable>()
            .AddTag(ServiceTagNames.Reset);

        RegisterAttributeForAutoconfiguration<AsControllerAttribute>((def, _) =>
        {
            if (!def.HasTag(ServiceTagNames.Controller))
                def.AddTag(ServiceTagNames.Controller);
        });

        RegisterAttributeForAutoconfiguration<AsEventListenerAttribute>((def, attr) =>
        {
            def.AddTag(ServiceTagNames.EventListener, new Dictionary<string, object?>
            {
                [ServiceTagAttributes.Event] = attr.EventType,
                [ServiceTagAttributes.Method] = attr.Method,
                [ServiceTagAttributes.Priority] = attr.Priority
            });
        });

        RegisterAttributeForAutoconfiguration<AutoconfigureAttribute>((def, attr) =>
        {
            def.IsLazy = attr.Lazy;
            if (!attr.Shared)
                def.Lifetime = ServiceLifetime.Transient;

            foreach (var tag in attr.Tags)
            {
                if (!def.HasTag(tag))
                    def.AddTag(tag);
            }
        });
    }

    private void ApplyAutoconfiguration(ServiceDefinition def)
    {
        if (!def.IsAutoconfigured || !_autoconfiguredDefinitions.Add(def))
            return;

        foreach (var rule in _autoconfigurationRules)
            rule.ApplyTo(def);

        foreach (var attrConfig in _attributeAutoconfigurators)
            attrConfig(def);
    }

    private void ApplyClassAliases(ServiceDefinition def)
    {
        if (!def.IsAutoconfigured || !_attributeAliasesProcessed.Add(def.ImplementationType))
            return;

        foreach (var aliasAttr in def.ImplementationType.GetCustomAttributes<AsAliasAttribute>(inherit: false))
        {
            if (aliasAttr.Id is not null && !_definitions.ContainsKey(aliasAttr.Id))
            {
                var targetType = def.ServiceType;
                _definitions[aliasAttr.Id] = new ServiceDefinition(aliasAttr.Id, targetType, def.Lifetime)
                {
                    Factory = c => c.Get(targetType),
                    IsAutoconfigured = false
                };
            }
        }
    }

    private void ApplyClassDecorators(ServiceDefinition def)
    {
        if (!def.IsAutoconfigured || !_attributeDecoratorsProcessed.Add(def.ImplementationType))
            return;

        foreach (var decoratorAttr in def.ImplementationType.GetCustomAttributes<AsDecoratorAttribute>(inherit: false))
        {
            if (_definitions.TryGetValue(decoratorAttr.Decorates, out var innerDef))
            {
                var decoratorType = def.ImplementationType;
                AddDecoratorEntry(decoratorAttr.Decorates, decoratorType, decoratorAttr.Priority, (inner, container, chain, activeSingleton) =>
                    _autowireResolver.InstantiateDecorator(decoratorType, decoratorAttr.Decorates, inner, container, chain, activeSingleton));
                innerDef.Instance = null;
            }
        }
    }

    private void AddDecoratorEntry(
        Type serviceType,
        Type? decoratorType,
        int priority,
        Func<object, IOrchestraContainer, ImmutableStack<Type>, Type?, object> factory)
    {
        if (!_decorators.TryGetValue(serviceType, out var entries))
        {
            entries = [];
            _decorators[serviceType] = entries;
        }

        entries.Add(new DecoratorEntry(decoratorType, priority, _decoratorSequence++, factory));
    }

    private void TrackRootDisposable(object instance)
    {
        if (instance is IDisposable or IAsyncDisposable && !ReferenceEquals(instance, this))
        {
            lock (_rootLock)
            {
                if (_disposed == 0 && !_rootDisposables.Contains(instance))
                    _rootDisposables.Add(instance);
            }
        }
    }

    private void ThrowIfCompiledOrDisposed()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        if (_isCompiled)
            throw new InvalidOperationException("Cannot modify the ContainerBuilder after it has been compiled.");
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        List<object> toDispose;
        lock (_rootLock)
        {
            toDispose = [.. _rootDisposables];
            _rootDisposables.Clear();
        }

        for (var i = toDispose.Count - 1; i >= 0; i--)
        {
            switch (toDispose[i])
            {
                case IDisposable disposable:
                    disposable.Dispose();
                    break;
                case IAsyncDisposable asyncDisposable:
                    asyncDisposable.DisposeAsync().AsTask().GetAwaiter().GetResult();
                    break;
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        List<object> toDispose;
        lock (_rootLock)
        {
            toDispose = [.. _rootDisposables];
            _rootDisposables.Clear();
        }

        for (var i = toDispose.Count - 1; i >= 0; i--)
        {
            switch (toDispose[i])
            {
                case IAsyncDisposable asyncDisposable:
                    await asyncDisposable.DisposeAsync().ConfigureAwait(false);
                    break;
                case IDisposable disposable:
                    disposable.Dispose();
                    break;
            }
        }
    }
}
