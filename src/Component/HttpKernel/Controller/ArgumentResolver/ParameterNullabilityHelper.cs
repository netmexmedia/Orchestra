using System.Collections.Concurrent;
using System.Reflection;

namespace Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

internal static class ParameterNullabilityHelper
{
    private static readonly ConcurrentDictionary<ParameterInfo, bool> Cache = new();
    private static readonly Lock ContextLock = new();
    private static readonly NullabilityInfoContext Context = new();

    public static bool AllowsNull(ParameterInfo parameter)
    {
        if (Nullable.GetUnderlyingType(parameter.ParameterType) is not null)
            return true;

        return Cache.GetOrAdd(parameter, static p =>
        {
            lock (ContextLock)
            {
                return Context.Create(p).WriteState == NullabilityState.Nullable;
            }
        });
    }
}