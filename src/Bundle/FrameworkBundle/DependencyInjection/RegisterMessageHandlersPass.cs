using System.Reflection;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.Messenger;
using Orchestra.Component.Messenger.Handler;

namespace Orchestra.Bundle.FrameworkBundle.DependencyInjection;

public class RegisterMessageHandlersPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        if (!builder.Has(typeof(MessageBus)))
            return;

        var bus = builder.Get<MessageBus>();

        foreach (var (definition, tag) in builder.FindTaggedServiceIds("messenger.message_handler"))
        {
            var handlerInstance = builder.Get(definition.ServiceType);
            var priority = tag.Attributes.TryGetValue("priority", out var p) && p is int prio ? prio : 0;
            var isAsync = tag.Attributes.TryGetValue("async", out var a) && a is bool asyncFlag && asyncFlag;
            var methodName = tag.Attributes.TryGetValue("method", out var m) && m is string name
                ? name
                : "InvokeAsync";

            var method = definition.ImplementationType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
                ?? throw new InvalidOperationException($"Handler \"{definition.ImplementationType.FullName}\" must define a public \"{methodName}\" method.");

            var messageType = tag.Attributes.TryGetValue("message", out var mt) && mt is Type explicitType
                ? explicitType
                : method.GetParameters().FirstOrDefault()?.ParameterType
                  ?? throw new InvalidOperationException($"Cannot determine message type for {definition.ImplementationType.FullName}.{methodName}.");

            bus.AddHandler(new RegisteredHandler(messageType, async (msg, ct) =>
            {
                var parameters = method.GetParameters();
                object?[] args = parameters.Length == 2 ? [msg, ct] : [msg];
                var result = method.Invoke(handlerInstance, args);
                if (result is Task task)
                    await task;
            }, priority, isAsync));
        }
    }
}
