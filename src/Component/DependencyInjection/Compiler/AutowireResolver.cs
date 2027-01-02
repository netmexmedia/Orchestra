using System.Collections;
using System.Collections.Immutable;
using System.Reflection;
using Orchestra.Component.DependencyInjection.Exception;
using Orchestra.Component.DependencyInjection.ParameterBag;
using Orchestra.Component.DependencyInjection.Scope;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.DependencyInjection.Compiler;

internal sealed class AutowireResolver(ContainerBuilder container)
{
    public object AutoWire(
        ServiceDefinition def,
        ServiceScope? scope,
        ImmutableStack<Type> resolutionChain,
        Type? activeSingleton)
    {
        var implementationType = def.ImplementationType;
        var constructors = implementationType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        if (constructors.Length == 0)
        {
            throw new AutowireException(
                implementationType,
                $"Cannot auto-wire \"{implementationType.FullName}\": no public constructor found.");
        }

        var ctor = SelectConstructor(constructors, def);
        var parameters = ctor.GetParameters();
        var args = new object?[parameters.Length];

        for (var i = 0; i < parameters.Length; i++)
        {
            var param = parameters[i];

            if (TryGetExplicitArgument(def, i, out var explicitArg))
            {
                args[i] = ResolveExplicitArgument(explicitArg, param.ParameterType, scope, resolutionChain, activeSingleton);
                continue;
            }

            args[i] = ResolveParameter(implementationType, param, scope, resolutionChain, activeSingleton);
        }

        return ctor.Invoke(args);
    }

    public object InstantiateDecorator(
        Type decoratorType,
        Type decoratedServiceType,
        object innerInstance,
        IOrchestraContainer effectiveContainer,
        ImmutableStack<Type> resolutionChain,
        Type? activeSingleton)
    {
        var constructors = decoratorType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        if (constructors.Length == 0)
        {
            throw new AutowireException(
                decoratorType,
                $"Cannot instantiate decorator \"{decoratorType.FullName}\": no public constructor found.");
        }

        var ctor = constructors.OrderByDescending(c => c.GetParameters().Length).First();
        var parameters = ctor.GetParameters();
        var args = new object?[parameters.Length];
        var scope = effectiveContainer as ServiceScope;

        for (var i = 0; i < parameters.Length; i++)
        {
            var param = parameters[i];
            if (param.ParameterType.IsAssignableFrom(decoratedServiceType)
                || param.ParameterType.IsInstanceOfType(innerInstance))
            {
                args[i] = innerInstance;
            }
            else if (container.Has(param.ParameterType))
            {
                args[i] = container.ResolveInScope(param.ParameterType, scope, resolutionChain, activeSingleton);
            }
            else if (param.HasDefaultValue)
            {
                args[i] = param.DefaultValue;
            }
            else
            {
                throw new AutowireException(
                    decoratorType,
                    $"Cannot auto-wire decorator \"{decoratorType.FullName}\": parameter \"{param.Name}\" of type \"{param.ParameterType.FullName}\" is not registered.");
            }
        }

        return ctor.Invoke(args);
    }

    public IEnumerable<Type> GetDirectConstructorDependencies(ServiceDefinition def)
    {
        if (def.Factory is not null || def.Instance is not null)
            yield break;

        var constructors = def.ImplementationType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        if (constructors.Length == 0)
            yield break;

        var ctor = SelectConstructor(constructors, def);
        var parameters = ctor.GetParameters();

        for (var i = 0; i < parameters.Length; i++)
        {
            var param = parameters[i];
            if (TryGetExplicitArgument(def, i, out var explicitArg))
            {
                if (explicitArg is Type serviceRef && container.Has(serviceRef) && !typeof(Type).IsAssignableFrom(param.ParameterType))
                    yield return serviceRef;
                continue;
            }

            var taggedIterator = param.GetCustomAttribute<TaggedIteratorAttribute>();
            if (taggedIterator is not null)
            {
                foreach (var (taggedDef, _) in container.FindTaggedServiceIds(taggedIterator.Tag))
                {
                    if (!TagIndexResolver.IsExcluded(taggedDef, taggedIterator.Exclude))
                        yield return taggedDef.ServiceType;
                }
                continue;
            }

            if (param.GetCustomAttribute<AutowireLocatorAttribute>() is not null)
                continue;

            var autowire = param.GetCustomAttribute<AutowireAttribute>();
            if (autowire?.Service is not null)
            {
                yield return autowire.Service;
                continue;
            }

            if (autowire?.Env is not null || autowire?.Param is not null)
                continue;

            var targetAttr = param.GetCustomAttribute<TargetAttribute>();
            if (targetAttr is not null)
            {
                var targetedType = FindTargetedServiceType(param.ParameterType, targetAttr.Name);
                if (targetedType is not null)
                {
                    yield return targetedType;
                    continue;
                }
            }

            if (container.Has(param.ParameterType))
                yield return param.ParameterType;
        }
    }

    public IEnumerable<Type> GetDecoratorDependencies(Type decoratorType, Type decoratedServiceType)
    {
        var constructors = decoratorType.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
        if (constructors.Length == 0)
            yield break;

        var ctor = constructors.OrderByDescending(c => c.GetParameters().Length).First();
        foreach (var param in ctor.GetParameters())
        {
            if (param.ParameterType.IsAssignableFrom(decoratedServiceType)
                || decoratedServiceType.IsAssignableFrom(param.ParameterType))
            {
                continue;
            }

            if (container.Has(param.ParameterType))
                yield return param.ParameterType;
        }
    }

    private object? ResolveParameter(
        Type implementationType,
        ParameterInfo param,
        ServiceScope? scope,
        ImmutableStack<Type> resolutionChain,
        Type? activeSingleton)
    {
        var autowire = param.GetCustomAttribute<AutowireAttribute>();
        var taggedIterator = param.GetCustomAttribute<TaggedIteratorAttribute>();
        var autowireLocator = param.GetCustomAttribute<AutowireLocatorAttribute>();
        var targetAttr = param.GetCustomAttribute<TargetAttribute>();

        if (taggedIterator is not null)
            return ResolveTaggedIterator(implementationType, param, taggedIterator, scope, activeSingleton);

        if (autowireLocator is not null)
            return ResolveAutowireLocator(implementationType, param, autowireLocator, scope);

        if (autowire?.Service is not null)
            return container.ResolveInScope(autowire.Service, scope, resolutionChain, activeSingleton);

        if (autowire?.Env is not null)
        {
            var rawEnv = Environment.GetEnvironmentVariable(autowire.Env)
                         ?? (param.HasDefaultValue ? param.DefaultValue?.ToString() : null)
                         ?? throw new EnvVarNotFoundException(autowire.Env);
            return ParameterValueConverter.ConvertValue(rawEnv, param.ParameterType);
        }

        if (autowire?.Param is not null)
        {
            var paramName = ParameterResolver.NormalizeParameterName(autowire.Param);
            var rawParam = container.GetParameter(paramName);
            return ParameterValueConverter.ConvertValue(rawParam, param.ParameterType);
        }

        if (targetAttr is not null
            && TryResolveTargetedService(param.ParameterType, targetAttr.Name, scope, resolutionChain, activeSingleton, out var targeted))
        {
            return targeted;
        }

        if (typeof(IServiceSubscriber).IsAssignableFrom(implementationType)
            && param.ParameterType == typeof(IServiceLocator<object>))
        {
            return BuildServiceSubscriberLocator(implementationType, scope);
        }

        if (container.Has(param.ParameterType))
            return container.ResolveInScope(param.ParameterType, scope, resolutionChain, activeSingleton);

        if (param.HasDefaultValue)
            return param.DefaultValue;

        throw new AutowireException(
            implementationType,
            $"Cannot auto-wire service \"{implementationType.FullName}\": parameter \"{param.Name}\" of type \"{param.ParameterType.FullName}\" is not registered.");
    }

    private static ConstructorInfo SelectConstructor(ConstructorInfo[] constructors, ServiceDefinition def)
    {
        var explicitCount = Math.Max(
            def.Arguments.Count,
            def.IndexedArguments.Count > 0 ? def.IndexedArguments.Keys.Max() + 1 : 0);

        if (explicitCount > 0)
        {
            var matching = constructors
                .Where(c => c.GetParameters().Length >= explicitCount)
                .OrderByDescending(c => c.GetParameters().Length)
                .FirstOrDefault();

            if (matching is not null)
                return matching;
        }

        return constructors.OrderByDescending(c => c.GetParameters().Length).First();
    }

    private static bool TryGetExplicitArgument(ServiceDefinition def, int index, out object? value)
    {
        if (def.IndexedArguments.TryGetValue(index, out value))
            return true;

        if (index < def.Arguments.Count)
        {
            value = def.Arguments[index];
            return true;
        }

        value = null;
        return false;
    }

    private object? ResolveExplicitArgument(
        object? rawArg,
        Type parameterType,
        ServiceScope? scope,
        ImmutableStack<Type> resolutionChain,
        Type? activeSingleton)
    {
        if (rawArg is string str)
        {
            var resolved = ParameterResolver.ResolvePlaceholders(str, container.GetParameter);
            return ParameterValueConverter.ConvertValue(resolved, parameterType);
        }

        if (rawArg is Type serviceRef && container.Has(serviceRef) && !typeof(Type).IsAssignableFrom(parameterType))
            return container.ResolveInScope(serviceRef, scope, resolutionChain, activeSingleton);

        return ParameterValueConverter.ConvertValue(rawArg, parameterType);
    }

    private Type? FindTargetedServiceType(Type parameterType, string targetName)
    {
        foreach (var def in container.Definitions.Values)
        {
            if (!parameterType.IsAssignableFrom(def.ServiceType) && !parameterType.IsAssignableFrom(def.ImplementationType))
                continue;

            if (string.Equals(def.Name, targetName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(def.ImplementationType.Name, targetName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(def.ServiceType.Name, targetName, StringComparison.OrdinalIgnoreCase))
            {
                return def.ServiceType;
            }
        }

        return null;
    }

    private bool TryResolveTargetedService(
        Type parameterType,
        string targetName,
        ServiceScope? scope,
        ImmutableStack<Type> resolutionChain,
        Type? activeSingleton,
        out object? service)
    {
        var serviceType = FindTargetedServiceType(parameterType, targetName);
        if (serviceType is not null)
        {
            service = container.ResolveInScope(serviceType, scope, resolutionChain, activeSingleton);
            return true;
        }

        service = null;
        return false;
    }

    private object BuildServiceSubscriberLocator(Type implementationType, ServiceScope? scope)
    {
        var subscribed = new List<SubscribedService>();

        var method = implementationType.GetMethod(
            nameof(IServiceSubscriber.GetSubscribedServices),
            BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
        if (method is not null && method.Invoke(null, null) is IEnumerable<SubscribedService> fromMethod)
        {
            subscribed.AddRange(fromMethod);
        }

        foreach (var member in implementationType.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static))
        {
            var attr = member.GetCustomAttribute<SubscribedServiceAttribute>();
            if (attr is null)
                continue;

            var inferredType = attr.ServiceType ?? member switch
            {
                MethodInfo m => m.ReturnType,
                PropertyInfo p => p.PropertyType,
                _ => null
            };

            if (inferredType is not null && inferredType != typeof(void))
            {
                var key = attr.Key ?? member.Name;
                subscribed.Add(new SubscribedService(key, inferredType, attr.Nullable));
            }
        }

        var map = new Dictionary<string, Type>(StringComparer.Ordinal);
        var nullable = new HashSet<string>(StringComparer.Ordinal);

        foreach (var entry in subscribed)
        {
            map[entry.Key] = entry.ServiceType;
            if (entry.Nullable)
                nullable.Add(entry.Key);
        }

        IOrchestraContainer effectiveContainer = scope is not null ? scope : container;
        return new ServiceLocator<object>(effectiveContainer, map, nullable);
    }

    private object ResolveTaggedIterator(
        Type implementationType,
        ParameterInfo param,
        TaggedIteratorAttribute attr,
        ServiceScope? scope,
        Type? activeSingleton)
    {
        var paramType = param.ParameterType;
        var isDictionary = TagIndexResolver.IsSupportedDictionaryType(paramType, out var dictElementType);
        var elementType = isDictionary
            ? dictElementType!
            : TagIndexResolver.GetEnumerableElementType(paramType)
              ?? throw new AutowireException(
                  implementationType,
                  $"Cannot auto-wire [TaggedIterator] parameter \"{param.Name}\" on \"{implementationType.FullName}\": unsupported collection type \"{paramType.FullName}\".");

        var entries = container.FindTaggedServiceIds(attr.Tag)
            .Where(item => !TagIndexResolver.IsExcluded(item.Definition, attr.Exclude))
            .Select(item => (
                item.Definition,
                item.Tag,
                Priority: TagIndexResolver.ResolveTagPriority(item.Definition, item.Tag, attr.DefaultPriorityMethod),
                Key: TagIndexResolver.ResolveTagIndex(item.Definition, item.Tag, attr.IndexAttribute, attr.DefaultIndexMethod)))
            .OrderByDescending(x => x.Priority)
            .ToList();

        if (isDictionary)
        {
            var dictType = typeof(Dictionary<,>).MakeGenericType(typeof(string), elementType);
            var dict = (IDictionary)Activator.CreateInstance(dictType, StringComparer.Ordinal)!;

            foreach (var entry in entries)
            {
                if (dict.Contains(entry.Key))
                    continue;

                var instance = container.ResolveInScope(entry.Definition.ServiceType, scope, ImmutableStack<Type>.Empty, activeSingleton);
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

        if (paramType.IsGenericType && paramType.GetGenericTypeDefinition() == typeof(IEnumerable<>))
        {
            var serviceTypes = entries.Select(e => e.Definition.ServiceType).ToArray();
            var helperMethod = typeof(AutowireResolver)
                .GetMethod(nameof(CreateLazyTaggedEnumerable), BindingFlags.NonPublic | BindingFlags.Instance)!
                .MakeGenericMethod(elementType);
            return helperMethod.Invoke(this, [implementationType, attr.Tag, serviceTypes, scope, activeSingleton])!;
        }

        var array = Array.CreateInstance(elementType, entries.Count);
        for (var i = 0; i < entries.Count; i++)
        {
            var instance = container.ResolveInScope(entries[i].Definition.ServiceType, scope, ImmutableStack<Type>.Empty, activeSingleton);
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
        var list = (IList)Activator.CreateInstance(listType)!;
        foreach (var item in array)
        {
            list.Add(item);
        }

        return list;
    }

    private IEnumerable<TElement> CreateLazyTaggedEnumerable<TElement>(
        Type implementationType,
        string tag,
        Type[] serviceTypes,
        ServiceScope? scope,
        Type? activeSingleton)
    {
        foreach (var serviceType in serviceTypes)
        {
            var instance = container.ResolveInScope(serviceType, scope, ImmutableStack<Type>.Empty, activeSingleton);
            if (instance is not TElement typed)
            {
                throw new AutowireException(
                    implementationType,
                    $"Tagged service \"{serviceType.FullName}\" for tag \"{tag}\" does not implement \"{typeof(TElement).FullName}\".");
            }

            yield return typed;
        }
    }

    private object ResolveAutowireLocator(
        Type implementationType,
        ParameterInfo param,
        AutowireLocatorAttribute attr,
        ServiceScope? scope)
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
            var entries = container.FindTaggedServiceIds(attr.Tag)
                .Where(item => !TagIndexResolver.IsExcluded(item.Definition, attr.Exclude))
                .Select(item => (
                    item.Definition,
                    Priority: TagIndexResolver.ResolveTagPriority(item.Definition, item.Tag, defaultPriorityMethod: null),
                    Key: TagIndexResolver.ResolveTagIndex(item.Definition, item.Tag, attr.IndexAttribute, attr.DefaultIndexMethod)))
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
            foreach (var def in container.Definitions.Values)
            {
                if (TagIndexResolver.IsExcluded(def, attr.Exclude))
                    continue;

                if (targetType.IsAssignableFrom(def.ImplementationType) || targetType.IsAssignableFrom(def.ServiceType))
                {
                    var key = TagIndexResolver.ResolveStaticStringMember(def.ImplementationType, attr.DefaultIndexMethod)
                              ?? def.ImplementationType.Name;
                    serviceMap.TryAdd(key, def.ServiceType);
                }
            }
        }

        IOrchestraContainer effectiveContainer = scope is not null ? scope : container;
        var locatorType = typeof(ServiceLocator<>).MakeGenericType(elementType);
        return Activator.CreateInstance(locatorType, effectiveContainer, serviceMap, null)!;
    }
}
