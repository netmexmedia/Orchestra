using System.Reflection;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Component.Messenger;
using Orchestra.Component.Messenger.Exception;
using Orchestra.Component.Messenger.Handler;

namespace Orchestra.Bundle.MessengerBundle.DependencyInjection.Compiler;

public sealed class RegisterMessageHandlersPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        if (!builder.Has(typeof(MessageBus)))
            return;

        var bus = builder.Get<MessageBus>();

        foreach (var (definition, tag) in builder.FindTaggedServiceIds(MessengerTags.MessageHandler))
        {
            var handlerInstance = builder.Get(definition.ServiceType);
            var priority = tag.GetAttribute(MessengerTags.HandlerAttributes.Priority, 0);
            var isAsync = tag.GetAttribute(MessengerTags.HandlerAttributes.Async, false);
            var methodName = tag.GetAttribute(MessengerTags.HandlerAttributes.Method, MessengerTags.HandlerAttributes.DefaultMethod);

            var method = definition.ImplementationType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
                ?? throw InvalidHandlerException.MissingHandlerMethod(definition.ImplementationType, methodName);

            var messageType = ResolveMessageType(definition.ImplementationType, method, tag);
            var invoker = CreateInvoker(handlerInstance, method);

            bus.AddHandler(new RegisteredHandler(messageType, invoker, priority, isAsync));
        }
    }

    private static Type ResolveMessageType(Type implementationType, MethodInfo method, ServiceTag tag)
    {
        var explicitType = tag.GetAttributeOrDefault<Type>(MessengerTags.HandlerAttributes.Message);
        if (explicitType is not null)
            return explicitType;

        return method.GetParameters().FirstOrDefault()?.ParameterType
            ?? throw InvalidHandlerException.UnresolvableMessageType(implementationType, method.Name);
    }

    private static Func<object, CancellationToken, Task> CreateInvoker(object handlerInstance, MethodInfo method)
    {
        var expectsCancellationToken = method.GetParameters().Length == 2;

        return async (msg, ct) =>
        {
            object?[] args = expectsCancellationToken ? [msg, ct] : [msg];
            var result = method.Invoke(handlerInstance, args);
            if (result is Task task)
                await task;
        };
    }
}
