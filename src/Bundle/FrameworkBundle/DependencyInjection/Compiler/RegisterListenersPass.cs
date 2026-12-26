using System.Reflection;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.EventDispatcher;

namespace Orchestra.Bundle.FrameworkBundle.DependencyInjection.Compiler;

public sealed class RegisterListenersPass : ICompilerPass
{
    private const string DefaultMethod = "InvokeAsync";

    public void Process(ContainerBuilder builder)
    {
        if (!builder.Has(typeof(EventDispatcher)))
            return;

        var dispatcher = builder.Get<EventDispatcher>();

        foreach (var (definition, tag) in builder.FindTaggedServiceIds(ServiceTagNames.EventListener))
        {
            var listenerInstance = builder.Get(definition.ServiceType);
            var priority = tag.GetAttribute(ServiceTagAttributes.Priority, 0);
            var methodName = tag.GetAttribute(ServiceTagAttributes.Method, DefaultMethod);

            var method = definition.ImplementationType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
                ?? throw new InvalidOperationException(
                    $"Listener \"{definition.ImplementationType.FullName}\" does not have a public \"{methodName}\" method.");

            var eventType = ResolveEventType(definition.ImplementationType, method, tag);
            var invoker = CreateInvoker(listenerInstance, method);

            dispatcher.AddRawListener(eventType, invoker, priority);
        }
    }

    private static Type ResolveEventType(Type implementationType, MethodInfo method, ServiceTag tag)
    {
        var explicitType = tag.GetAttributeOrDefault<Type>(ServiceTagAttributes.Event);
        if (explicitType is not null)
            return explicitType;

        return method.GetParameters().FirstOrDefault()?.ParameterType
            ?? throw new InvalidOperationException($"Cannot determine event type for {implementationType.FullName}.{method.Name}.");
    }

    private static Func<object, CancellationToken, Task> CreateInvoker(object listenerInstance, MethodInfo method)
    {
        var expectsCancellationToken = method.GetParameters().Length == 2;

        return async (@event, ct) =>
        {
            object?[] args = expectsCancellationToken ? [@event, ct] : [@event];
            var result = method.Invoke(listenerInstance, args);
            if (result is Task task)
                await task;
        };
    }
}
