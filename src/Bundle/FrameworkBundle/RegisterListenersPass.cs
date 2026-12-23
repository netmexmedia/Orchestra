using System.Reflection;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.EventDispatcher;

namespace Orchestra.Bundle.FrameworkBundle.DependencyInjection;

public class RegisterListenersPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        if (!builder.Has(typeof(EventDispatcher)))
            return;

        var dispatcher = builder.Get<EventDispatcher>();

        foreach (var (definition, tag) in builder.FindTaggedServiceIds("kernel.event_listener"))
        {
            var listenerInstance = builder.Get(definition.ServiceType);
            var priority = tag.Attributes.TryGetValue("priority", out var p) && p is int prio ? prio : 0;
            var methodName = tag.Attributes.TryGetValue("method", out var m) && m is string name
                ? name
                : "InvokeAsync";

            var method = definition.ImplementationType.GetMethod(
                methodName,
                BindingFlags.Public | BindingFlags.Instance);

            if (method is null)
            {
                throw new InvalidOperationException(
                    $"Listener \"{definition.ImplementationType.FullName}\" does not have a public \"{methodName}\" method.");
            }

            // Infer EventType from attribute or first parameter of the listener method
            var eventType = tag.Attributes.TryGetValue("event", out var et) && et is Type explicitType
                ? explicitType
                : method.GetParameters().FirstOrDefault()?.ParameterType
                  ?? throw new InvalidOperationException($"Cannot determine event type for {definition.ImplementationType.FullName}.{methodName}.");

            dispatcher.AddRawListener(eventType, async (@event, ct) =>
            {
                var parameters = method.GetParameters();
                object?[] args = parameters.Length == 2
                    ? [@event, ct]
                    : [@event];

                var result = method.Invoke(listenerInstance, args);
                if (result is Task task)
                    await task;
            }, priority);
        }
    }
}
