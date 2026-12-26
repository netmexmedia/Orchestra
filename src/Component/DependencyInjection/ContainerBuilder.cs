using System.Reflection;
using Orchestra.Component.Console;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Scheduler;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.DependencyInjection;

public class ContainerBuilder : IOrchestraContainer
{
    private readonly Dictionary<Type, ServiceDefinition> _definitions = new();
    private readonly List<ICompilerPass> _compilerPasses = [];
    private readonly HashSet<Type> _resolving = [];
    private bool _isCompiled;

    public IReadOnlyDictionary<Type, ServiceDefinition> Definitions => _definitions;

    public bool HasParameter(string name) => _parameters.ContainsKey(name);
    
    public ServiceDefinition Register<TService, TImplementation>(ServiceLifetime lifetime = ServiceLifetime.Singleton)
        where TImplementation : class, TService
    {
        var def = new ServiceDefinition(typeof(TService), typeof(TImplementation), lifetime);
        _definitions[typeof(TService)] = def;
        return def;
    }

    public ServiceDefinition Register<TImplementation>(ServiceLifetime lifetime = ServiceLifetime.Singleton)
        where TImplementation : class
        => Register<TImplementation, TImplementation>(lifetime);

    public ServiceDefinition RegisterInstance<TService>(TService instance) where TService : notnull
    {
        var def = new ServiceDefinition(typeof(TService), instance.GetType(), ServiceLifetime.Singleton)
        {
            Instance = instance
        };
        _definitions[typeof(TService)] = def;
        return def;
    }
    
    public ServiceDefinition Register<TService>(Func<IOrchestraContainer, TService> factory, ServiceLifetime lifetime = ServiceLifetime.Singleton)
        where TService : class
    {
        var def = new ServiceDefinition(typeof(TService), typeof(TService), lifetime)
        {
            Factory = c => factory(c)
        };
        _definitions[typeof(TService)] = def;
        return def;
    }


    public void AddCompilerPass(ICompilerPass pass) => _compilerPasses.Add(pass);

    public void ScanAssembly(Assembly assembly, Func<Type, bool>? filter = null)
    {
        var types = assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false });

        foreach (var type in types)
        {
            if (filter is not null && !filter(type))
                continue;

            if (!_definitions.ContainsKey(type))
            {
                var def = new ServiceDefinition(type, type, ServiceLifetime.Singleton);
                ApplyAutoConfigurationTags(type, def);
                _definitions[type] = def;
            }
        }
    }

    private static void ApplyAutoConfigurationTags(Type type, ServiceDefinition def)
    {
        if (type.GetCustomAttribute<AsControllerAttribute>() is not null)
        {
            def.AddTag("controller.service_arguments");
        }

        foreach (var listenerAttr in type.GetCustomAttributes<AsEventListenerAttribute>())
        {
            def.AddTag("kernel.event_listener", new Dictionary<string, object?>
            {
                ["event"] = listenerAttr.EventType,
                ["method"] = listenerAttr.Method,
                ["priority"] = listenerAttr.Priority
            });
        }

        if (type.GetCustomAttribute<AsCommandAttribute>() is { } cmdAttr)
        {
            def.AddTag("console.command", new Dictionary<string, object?>
            {
                ["name"] = cmdAttr.Name,
                ["description"] = cmdAttr.Description
            });
        }

        foreach (var handlerAttr in type.GetCustomAttributes<AsMessageHandlerAttribute>())
        {
            def.AddTag("messenger.message_handler", new Dictionary<string, object?>
            {
                ["message"] = handlerAttr.MessageType,
                ["method"] = handlerAttr.Method,
                ["priority"] = handlerAttr.Priority,
                ["async"] = handlerAttr.Async
            });
        }

        foreach (var taskAttr in type.GetCustomAttributes<AsPeriodicTaskAttribute>())
        {
            def.AddTag("scheduler.periodic_task", new Dictionary<string, object?>
            {
                ["interval"] = taskAttr.EverySeconds,
                ["description"] = taskAttr.Description
            });
        }
    }

    public IEnumerable<(ServiceDefinition Definition, ServiceTag Tag)> FindTaggedServiceIds(string tagName)
    {
        foreach (var def in _definitions.Values)
        {
            foreach (var tag in def.Tags.Where(t => t.Name == tagName))
            {
                yield return (def, tag);
            }
        }
    }

    public void Compile()
    {
        if (_isCompiled) return;

        RegisterInstance<IOrchestraContainer>(this);
        RegisterInstance(this);

        foreach (var pass in _compilerPasses)
        {
            pass.Process(this);
        }

        _isCompiled = true;
    }

    public bool Has(Type serviceType) => _definitions.ContainsKey(serviceType);

    public T Get<T>() where T : notnull => (T)Get(typeof(T));

    public object Get(Type serviceType)
    {
        if (!_definitions.TryGetValue(serviceType, out var def))
        {
            throw new InvalidOperationException(
                $"Service \"{serviceType.FullName}\" is not registered in the Orchestra container.");
        }

        if (def.Lifetime == ServiceLifetime.Singleton && def.Instance is not null)
            return def.Instance;

        if (!_resolving.Add(serviceType))
        {
            throw new InvalidOperationException(
                $"Circular dependency detected while resolving \"{serviceType.FullName}\".");
        }

        try
        {
            var instance = def.Factory is not null
                ? def.Factory(this)
                : AutoWire(def.ImplementationType);

            if (def.Lifetime == ServiceLifetime.Singleton)
                def.Instance = instance;

            return instance;
        }
        finally
        {
            _resolving.Remove(serviceType);
        }
    }

    private object AutoWire(Type implementationType)
    {
        var constructors = implementationType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        if (constructors.Length == 0)
        {
            throw new InvalidOperationException(
                $"Cannot auto-wire \"{implementationType.FullName}\": no public constructor found.");
        }

        var ctor = constructors.OrderByDescending(c => c.GetParameters().Length).First();
        var parameters = ctor.GetParameters();
        var args = new object?[parameters.Length];

        for (var i = 0; i < parameters.Length; i++)
        {
            var param = parameters[i];
            var autowire = param.GetCustomAttribute<AutowireAttribute>();

            if (autowire?.Env is not null)
            {
                var rawEnv = Environment.GetEnvironmentVariable(autowire.Env)
                             ?? (param.HasDefaultValue ? param.DefaultValue?.ToString() : null)
                             ?? throw new InvalidOperationException($"Environment variable \"{autowire.Env}\" is not set.");
                args[i] = Convert.ChangeType(rawEnv, param.ParameterType);
            }
            else if (autowire?.Param is not null)
            {
                var rawParam = GetParameter(autowire.Param);
                args[i] = rawParam is not null ? Convert.ChangeType(rawParam, param.ParameterType) : null;
            }
            else if (Has(param.ParameterType))
            {
                args[i] = Get(param.ParameterType);
            }
            else if (param.HasDefaultValue)
            {
                args[i] = param.DefaultValue;
            }
            else
            {
                throw new InvalidOperationException(
                    $"Cannot auto-wire service \"{implementationType.FullName}\": parameter \"{param.Name}\" of type \"{param.ParameterType.FullName}\" is not registered.");
            }
        }

        return ctor.Invoke(args);
    }

    private readonly Dictionary<string, object?> _parameters = new(StringComparer.OrdinalIgnoreCase);

    public void SetParameter(string name, object? value) => _parameters[name] = value;

    public object? GetParameter(string name)
    {
        if (!_parameters.TryGetValue(name, out var value))
            throw new InvalidOperationException($"Parameter \"{name}\" is not defined in the Orchestra container.");

        return value is string str ? ResolveEnvPlaceholders(str) : value;
    }

    private static string ResolveEnvPlaceholders(string input)
    {
        if (input.StartsWith("%env(", StringComparison.Ordinal) && input.EndsWith(")%", StringComparison.Ordinal))
        {
            var envName = input[5..^2];
            return Environment.GetEnvironmentVariable(envName)
                   ?? throw new InvalidOperationException($"Environment variable \"{envName}\" is not set.");
        }
        return input;
    }
    
    public ServiceDefinition? TryRegister<TService, TImplementation>(ServiceLifetime lifetime = ServiceLifetime.Singleton)
        where TImplementation : class, TService
        => Has(typeof(TService)) ? null : Register<TService, TImplementation>(lifetime);

    public ServiceDefinition? TryRegister<TImplementation>(ServiceLifetime lifetime = ServiceLifetime.Singleton)
        where TImplementation : class
        => Has(typeof(TImplementation)) ? null : Register<TImplementation>(lifetime);

    public ServiceDefinition? TryRegisterInstance<TService>(TService instance) where TService : notnull
        => Has(typeof(TService)) ? null : RegisterInstance(instance);

    public void SetAlias(Type aliasType, Type targetType)
    {
        var def = new ServiceDefinition(aliasType, targetType, ServiceLifetime.Singleton)
        {
            Factory = c => c.Get(targetType)
        };
        _definitions[aliasType] = def;
    }

    public void Decorate<TService>(Func<TService, IOrchestraContainer, TService> decorator) where TService : class
    {
        if (!_definitions.TryGetValue(typeof(TService), out var innerDef))
            throw new InvalidOperationException($"Cannot decorate \"{typeof(TService).FullName}\": service is not registered.");

        var innerFactory = innerDef.Factory ?? (c => AutoWire(innerDef.ImplementationType));
        innerDef.Instance = null;
        innerDef.Factory = c => decorator((TService)innerFactory(c), c);
    }
}
