using System.Reflection;
using Orchestra.Component.DependencyInjection.Compiler;
using Orchestra.Contracts.Service;

namespace Orchestra.Component.DependencyInjection;

public sealed class ServicesResetter(
    IOrchestraContainer container,
    IReadOnlyList<(Type ServiceType, string? Method)> resettableServices) : IResettable
{
    public static ServicesResetter FromContainer(ContainerBuilder builder)
    {
        var entries = builder.FindTaggedServiceIds(ServiceTagNames.Reset)
            .Select(item => (
                item.Definition.ServiceType,
                Method: item.Tag.GetAttributeOrDefault<string>(ServiceTagAttributes.ResetMethod)))
            .ToList();

        return new ServicesResetter(builder, entries);
    }

    public void Reset()
    {
        foreach (var (serviceType, methodName) in resettableServices)
        {
            if (!container.Has(serviceType))
                continue;

            var instance = container.Get(serviceType);
            if (instance is IResettable resettable && string.IsNullOrWhiteSpace(methodName))
            {
                resettable.Reset();
                continue;
            }

            var targetMethod = string.IsNullOrWhiteSpace(methodName) ? nameof(IResettable.Reset) : methodName;
            var method = instance.GetType().GetMethod(targetMethod, BindingFlags.Public | BindingFlags.Instance, Type.EmptyTypes);
            method?.Invoke(instance, null);
        }
    }
}