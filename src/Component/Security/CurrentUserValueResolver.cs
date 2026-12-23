using System.Reflection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Controller.ArgumentResolver;
using Orchestra.Component.Security.Authorization;
using Orchestra.Contracts.Security;

namespace Orchestra.Component.Security;

public class CurrentUserValueResolver : IArgumentValueResolver
{
    public bool Supports(Request request, ParameterInfo parameter)
        => parameter.GetCustomAttribute<CurrentUserAttribute>() is not null
           || typeof(IUser).IsAssignableFrom(parameter.ParameterType);

    public object? Resolve(Request request, ParameterInfo parameter)
    {
        var user = request.Attributes.Get<IUser>(FirewallListener.UserAttributeKey);

        if (user is null)
        {
            var nullability = new NullabilityInfoContext().Create(parameter);
            if (nullability.WriteState == NullabilityState.Nullable || parameter.HasDefaultValue)
                return null;

            throw new AuthenticationException("Controller requires an authenticated [CurrentUser].");
        }

        return user;
    }
}