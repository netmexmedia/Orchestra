using System.Collections.Concurrent;
using System.Reflection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Controller.ArgumentResolver;
using Orchestra.Component.Security.Authorization;
using Orchestra.Contracts.Security;
using Orchestra.Contracts.Security.Exception;

namespace Orchestra.Component.Security;

public class CurrentUserValueResolver : IArgumentValueResolver
{
    private static readonly ConcurrentDictionary<ParameterInfo, bool> NullableCache = new();
    private static readonly Lock NullabilityLock = new();

    public bool Supports(Request request, ParameterInfo parameter)
        => parameter.GetCustomAttribute<CurrentUserAttribute>() is not null
           || typeof(IUser).IsAssignableFrom(parameter.ParameterType);

    public object? Resolve(Request request, ParameterInfo parameter)
    {
        var user = request.Attributes.Get<IUser>(FirewallListener.UserAttributeKey);
        var isNullable = IsNullableParameter(parameter);

        if (user is null)
        {
            if (isNullable || parameter.HasDefaultValue)
                return parameter.HasDefaultValue ? parameter.DefaultValue : null;

            throw new AuthenticationException("Controller requires an authenticated [CurrentUser].");
        }

        if (!parameter.ParameterType.IsInstanceOfType(user))
        {
            if (isNullable || parameter.HasDefaultValue)
                return parameter.HasDefaultValue ? parameter.DefaultValue : null;

            throw new AccessDeniedException(
                $"Authenticated user of type \"{user.GetType().Name}\" does not match expected parameter type \"{parameter.ParameterType.Name}\".");
        }

        return user;
    }

    private static bool IsNullableParameter(ParameterInfo parameter)
        => NullableCache.GetOrAdd(parameter, static p =>
        {
            lock (NullabilityLock)
            {
                return new NullabilityInfoContext().Create(p).WriteState == NullabilityState.Nullable;
            }
        });
}