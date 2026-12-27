using System.Reflection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.DependencyInjection.Exception;
using Orchestra.Contracts.Messenger;
using Orchestra.Contracts.Scheduler;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.DependencyInjection;

public class ContainerBuilder : IOrchestraContainer
{
    private const string CommandAttributeTypeName = "Orchestra.Component.Console.Attribute.AsCommandAttribute";

    private sealed record DecoratorEntry(int Priority, int Order, Func<object, IOrchestraContainer, object> Factory);

    private readonly Dictionary<Type, ServiceDefinition> _definitions = new();
    private readonly Dictionary<Type, List<DecoratorEntry>> _decorators = new();
    private readonly List<AutoconfigurationRule> _autoconfigurationRules = [];
    private readonly Dictionary<string, object?> _parameters = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<ICompilerPass> _compilerPasses = [];
    private readonly HashSet<Type> _resolving = [];
    private readonly HashSet<ServiceDefinition> _autoconfiguredDefinitions = [];
    private int _decoratorSequence;
    private bool _isCompiled;

    public IReadOnlyDictionary<Type, ServiceDefinition> Definitions => _definitions;

    public bool HasParameter(string name) => _parameters.ContainsKey(name);

    public void SetParameter(string name, object? value) => _parameters[name] = value;

    public object? GetParameter(string name)
    {
        if (!_parameters.TryGetValue(name, out var value))
            throw new ParameterNotFoundException(name);

        return value is string str ? ResolveEnvPlaceholders(str) : value;
    }

    public AutoconfigurationRule RegisterForAutoconfiguration<TInterface>()
    {
        var rule = new AutoconfigurationRule(typeof(TInterface));
        _autoconfigurationRules.Add(rule);
        return rule;
    }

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
        var lifetime = _definitions.TryGetValue(targetType, out var targetDef)
            ? targetDef.Lifetime
            : ServiceLifetime.Singleton;

        var def = new ServiceDefinition(aliasType, targetType, lifetime)
        {
            Factory = c => c.Get(targetType)
        };
        _definitions[aliasType] = def;
    }

    public void Decorate<TService>(Func<TService, IOrchestraContainer, TService> decorator, int priority = 0)
        where TService : class
    {
        if (!_definitions.TryGetValue(typeof(TService), out var innerDef))
            throw new ServiceNotFoundException(typeof(TService), $"Cannot decorate \"{typeof(TService).FullName}\": service is not registered.");

        if (!_decorators.TryGetValue(typeof(TService), out var entries))
        {
            entries = [];
            _decorators[typeof(TService)] = entries;
        }

        entries.Add(new DecoratorEntry(
            priority,
            _decoratorSequence++,
            (inner, container) => decorator((TService)inner, container)));

        innerDef.Instance = null;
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
                ApplyAutoconfigurationRules(def);
                _definitions[type] = def;
            }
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

        foreach (var def in _definitions.Values)
        {
            ApplyAutoconfigurationRules(def);
        }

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
            throw new ServiceNotFoundException(serviceType);

        if (def.Lifetime == ServiceLifetime.Singleton && def.Instance is not null)
            return def.Instance;

        if (!_resolving.Add(serviceType))
            throw new ServiceCircularReferenceException(serviceType);

        try
        {
            Func<IOrchestraContainer, object> factory = def.Factory is not null
                ? def.Factory
                : _ => AutoWire(def.ImplementationType);

            if (_decorators.TryGetValue(serviceType, out var decorators) && decorators.Count > 0)
            {
                foreach (var entry in decorators.OrderBy(d => d.Priority).ThenBy(d => d.Order))
                {
                    var currentFactory = factory;
                    var decoratorFactory = entry.Factory;
                    factory = c => decoratorFactory(currentFactory(c), c);
                }
            }

            var instance = factory(this);

            if (def.Lifetime == ServiceLifetime.Singleton)
                def.Instance = instance;

            return instance;
        }
        finally
        {
            _resolving.Remove(serviceType);
        }
    }

    private void ApplyAutoconfigurationRules(ServiceDefinition def)
    {
        if (_autoconfigurationRules.Count == 0 || !_autoconfiguredDefinitions.Add(def))
            return;

        foreach (var rule in _autoconfigurationRules)
        {
            rule.ApplyTo(def);
        }
    }

    private static void ApplyAutoConfigurationTags(Type type, ServiceDefinition def)
    {
        if (type.GetCustomAttribute<AsControllerAttribute>() is not null)
        {
            def.AddTag(ServiceTagNames.Controller);
        }

        foreach (var listenerAttr in type.GetCustomAttributes<AsEventListenerAttribute>())
        {
            def.AddTag(ServiceTagNames.EventListener, new Dictionary<string, object?>
            {
                [ServiceTagAttributes.Event] = listenerAttr.EventType,
                [ServiceTagAttributes.Method] = listenerAttr.Method,
                [ServiceTagAttributes.Priority] = listenerAttr.Priority
            });
        }

        var cmdAttr = type.GetCustomAttributes(inherit: false)
            .FirstOrDefault(a => a.GetType().FullName == CommandAttributeTypeName);
        if (cmdAttr is not null)
        {
            var cmdType = cmdAttr.GetType();
            def.AddTag(ServiceTagNames.ConsoleCommand, new Dictionary<string, object?>
            {
                [ServiceTagAttributes.Name] = cmdType.GetProperty("Name")?.GetValue(cmdAttr),
                [ServiceTagAttributes.Description] = cmdType.GetProperty("Description")?.GetValue(cmdAttr)
            });
        }

        foreach (var handlerAttr in type.GetCustomAttributes<AsMessageHandlerAttribute>())
        {
            def.AddTag(ServiceTagNames.MessageHandler, new Dictionary<string, object?>
            {
                [ServiceTagAttributes.Message] = handlerAttr.MessageType,
                [ServiceTagAttributes.Method] = handlerAttr.Method,
                [ServiceTagAttributes.Priority] = handlerAttr.Priority,
                [ServiceTagAttributes.Async] = handlerAttr.Async
            });
        }

        foreach (var taskAttr in type.GetCustomAttributes<AsPeriodicTaskAttribute>())
        {
            def.AddTag(ServiceTagNames.PeriodicTask, new Dictionary<string, object?>
            {
                [ServiceTagAttributes.Interval] = taskAttr.EverySeconds,
                [ServiceTagAttributes.Description] = taskAttr.Description
            });
        }
    }

    private object AutoWire(Type implementationType)
    {
        var constructors = implementationType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        if (constructors.Length == 0)
        {
            throw new AutowireException(
                implementationType,
                $"Cannot auto-wire \"{implementationType.FullName}\": no public constructor found.");
        }

        var ctor = constructors.OrderByDescending(c => c.GetParameters().Length).First();
        var parameters = ctor.GetParameters();
        var args = new object?[parameters.Length];

        for (var i = 0; i < parameters.Length; i++)
        {
            var param = parameters[i];
            var autowire = param.GetCustomAttribute<AutowireAttribute>();
            var taggedIterator = param.GetCustomAttribute<TaggedIteratorAttribute>();
            var autowireLocator = param.GetCustomAttribute<AutowireLocatorAttribute>();

            if (taggedIterator is not null)
            {
                args[i] = ResolveTaggedIterator(implementationType, param, taggedIterator);
            }
            else if (autowireLocator is not null)
            {
                args[i] = ResolveAutowireLocator(implementationType, param, autowireLocator);
            }
            else if (autowire?.Env is not null)
            {
                var rawEnv = Environment.GetEnvironmentVariable(autowire.Env)
                             ?? (param.HasDefaultValue ? param.DefaultValue?.ToString() : null)
                             ?? throw new EnvVarNotFoundException(autowire.Env);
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
                throw new AutowireException(
                    implementationType,
                    $"Cannot auto-wire service \"{implementationType.FullName}\": parameter \"{param.Name}\" of type \"{param.ParameterType.FullName}\" is not registered.");
            }
        }

        return ctor.Invoke(args);
    }

    private object ResolveTaggedIterator(Type implementationType, ParameterInfo param, TaggedIteratorAttribute attr)
    {
        var paramType = param.ParameterType;
        var isDictionary = IsSupportedDictionaryType(paramType, out var dictElementType);
        var elementType = isDictionary
            ? dictElementType!
            : GetEnumerableElementType(paramType)
              ?? throw new AutowireException(
                  implementationType,
                  $"Cannot auto-wire [TaggedIterator] parameter \"{param.Name}\" on \"{implementationType.FullName}\": unsupported collection type \"{paramType.FullName}\".");

        var entries = FindTaggedServiceIds(attr.Tag)
            .Where(item => !IsExcluded(item.Definition, attr.Exclude))
            .Select(item => (
                item.Definition,
                item.Tag,
                Priority: ResolveTagPriority(item.Definition, item.Tag, attr.DefaultPriorityMethod),
                Key: ResolveTagIndex(item.Definition, item.Tag, attr.IndexAttribute, attr.DefaultIndexMethod)))
            .OrderByDescending(x => x.Priority)
            .ToList();

        if (isDictionary)
        {
            var dictType = typeof(Dictionary<,>).MakeGenericType(typeof(string), elementType);
            var dict = (System.Collections.IDictionary)Activator.CreateInstance(dictType, StringComparer.Ordinal)!;

            foreach (var entry in entries)
            {
                // Higher priority was sorted first; skip lower-priority duplicates for the same key
                if (dict.Contains(entry.Key))
                    continue;

                var instance = Get(entry.Definition.ServiceType);
                if (!elementType.IsInstanceOfType(instance))
                {
                    throw new AutowireException(
                        implementationType,
                        $"Tagged service \"{entry.Definition.ServiceType.FullName}\" for tag \"{attr.Tag}\" does not implement \"{elementType.FullName}\".");
                }

                dict[entry.Key] = instance;
            }

            return dict;
        }

        var array = Array.CreateInstance(elementType, entries.Count);
        for (var i = 0; i < entries.Count; i++)
        {
            var instance = Get(entries[i].Definition.ServiceType);
            if (!elementType.IsInstanceOfType(instance))
            {
                throw new AutowireException(
                    implementationType,
                    $"Tagged service \"{entries[i].Definition.ServiceType.FullName}\" for tag \"{attr.Tag}\" does not implement \"{elementType.FullName}\".");
            }

            array.SetValue(instance, i);
        }

        if (paramType.IsArray || paramType.IsInstanceOfType(array))
            return array;

        var listType = typeof(List<>).MakeGenericType(elementType);
        var list = (System.Collections.IList)Activator.CreateInstance(listType)!;
        foreach (var item in array)
        {
            list.Add(item);
        }

        return list;
    }

    private object ResolveAutowireLocator(Type implementationType, ParameterInfo param, AutowireLocatorAttribute attr)
    {
        var paramType = param.ParameterType;
        if (!paramType.IsGenericType || paramType.GetGenericTypeDefinition() != typeof(IServiceLocator<>))
        {
            throw new AutowireException(
                implementationType,
                $"Cannot auto-wire [AutowireLocator] parameter \"{param.Name}\" on \"{implementationType.FullName}\": expected IServiceLocator<T>, got \"{paramType.FullName}\".");
        }

        var elementType = paramType.GetGenericArguments()[0];
        var serviceMap = new Dictionary<string, Type>(StringComparer.Ordinal);

        if (attr.Tag is not null)
        {
            var entries = FindTaggedServiceIds(attr.Tag)
                .Where(item => !IsExcluded(item.Definition, attr.Exclude))
                .Select(item => (
                    item.Definition,
                    Priority: ResolveTagPriority(item.Definition, item.Tag, defaultPriorityMethod: null),
                    Key: ResolveTagIndex(item.Definition, item.Tag, attr.IndexAttribute, attr.DefaultIndexMethod)))
                .OrderByDescending(x => x.Priority);

            foreach (var entry in entries)
            {
                if (!elementType.IsAssignableFrom(entry.Definition.ImplementationType)
                    && !elementType.IsAssignableFrom(entry.Definition.ServiceType))
                {
                    throw new AutowireException(
                        implementationType,
                        $"Tagged service \"{entry.Definition.ServiceType.FullName}\" for locator tag \"{attr.Tag}\" is not assignable to \"{elementType.FullName}\".");
                }

                serviceMap.TryAdd(entry.Key, entry.Definition.ServiceType);
            }
        }
        else
        {
            var targetType = attr.ServiceType ?? elementType;
            foreach (var def in _definitions.Values)
            {
                if (IsExcluded(def, attr.Exclude))
                    continue;

                if (targetType.IsAssignableFrom(def.ImplementationType) || targetType.IsAssignableFrom(def.ServiceType))
                {
                    var key = ResolveStaticStringMember(def.ImplementationType, attr.DefaultIndexMethod)
                              ?? def.ImplementationType.Name;
                    serviceMap.TryAdd(key, def.ServiceType);
                }
            }
        }

        var locatorType = typeof(ServiceLocator<>).MakeGenericType(elementType);
        return Activator.CreateInstance(locatorType, this, serviceMap)!;
    }

    private static bool IsExcluded(ServiceDefinition def, string[] exclude)
    {
        if (exclude.Length == 0)
            return false;

        return exclude.Any(ex =>
            string.Equals(ex, def.ImplementationType.FullName, StringComparison.Ordinal) ||
            string.Equals(ex, def.ImplementationType.Name, StringComparison.Ordinal) ||
            string.Equals(ex, def.ServiceType.FullName, StringComparison.Ordinal) ||
            string.Equals(ex, def.ServiceType.Name, StringComparison.Ordinal));
    }

    private static int ResolveTagPriority(ServiceDefinition def, ServiceTag tag, string? defaultPriorityMethod)
    {
        if (tag.Attributes.TryGetValue(ServiceTagAttributes.Priority, out var rawPriority) && rawPriority is not null)
        {
            return Convert.ToInt32(rawPriority);
        }

        if (!string.IsNullOrWhiteSpace(defaultPriorityMethod))
        {
            var method = def.ImplementationType.GetMethod(
                defaultPriorityMethod,
                BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            if (method is not null && method.GetParameters().Length == 0)
            {
                var result = method.Invoke(null, null);
                if (result is not null)
                    return Convert.ToInt32(result);
            }
        }

        return 0;
    }

    private static string ResolveTagIndex(
        ServiceDefinition def,
        ServiceTag tag,
        string? indexAttribute,
        string? defaultIndexMethod)
    {
        var attrName = indexAttribute ?? ServiceTagAttributes.Key;
        if (tag.Attributes.TryGetValue(attrName, out var rawKey) && rawKey is not null)
        {
            return rawKey.ToString()!;
        }

        if (indexAttribute is null && tag.Attributes.TryGetValue(ServiceTagAttributes.Index, out var rawIndex) && rawIndex is not null)
        {
            return rawIndex.ToString()!;
        }

        var staticKey = ResolveStaticStringMember(def.ImplementationType, defaultIndexMethod);
        return staticKey ?? def.ImplementationType.Name;
    }

    private static string? ResolveStaticStringMember(Type type, string? memberName)
    {
        if (string.IsNullOrWhiteSpace(memberName))
            return null;

        var method = type.GetMethod(memberName, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        if (method is not null && method.GetParameters().Length == 0)
        {
            return method.Invoke(null, null)?.ToString();
        }

        var prop = type.GetProperty(memberName, BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        if (prop is not null)
        {
            return prop.GetValue(null)?.ToString();
        }

        return null;
    }

    private static bool IsSupportedDictionaryType(Type type, out Type? valueType)
    {
        valueType = null;
        if (!type.IsGenericType)
            return false;

        var genericDef = type.GetGenericTypeDefinition();
        var args = type.GetGenericArguments();
        if (args[0] != typeof(string))
            return false;

        if (genericDef == typeof(IReadOnlyDictionary<,>)
            || genericDef == typeof(IDictionary<,>)
            || genericDef == typeof(Dictionary<,>))
        {
            valueType = args[1];
            return true;
        }

        return false;
    }

    private static Type? GetEnumerableElementType(Type type)
    {
        if (type.IsArray)
            return type.GetElementType();

        if (!type.IsGenericType)
            return null;

        var genericDef = type.GetGenericTypeDefinition();
        if (genericDef == typeof(IEnumerable<>)
            || genericDef == typeof(IReadOnlyList<>)
            || genericDef == typeof(IReadOnlyCollection<>)
            || genericDef == typeof(IList<>)
            || genericDef == typeof(ICollection<>)
            || genericDef == typeof(List<>))
        {
            return type.GetGenericArguments()[0];
        }

        return null;
    }

    private static string ResolveEnvPlaceholders(string input)
    {
        if (input.StartsWith(ParameterPlaceholders.EnvPrefix, StringComparison.Ordinal)
            && input.EndsWith(ParameterPlaceholders.EnvSuffix, StringComparison.Ordinal))
        {
            var envName = input[ParameterPlaceholders.EnvPrefix.Length..^ParameterPlaceholders.EnvSuffix.Length];
            return Environment.GetEnvironmentVariable(envName)
                   ?? throw new EnvVarNotFoundException(envName);
        }
        return input;
    }
}
