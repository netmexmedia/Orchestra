using System.Reflection;
using Orchestra.Component.HttpFoundation;
using Orchestra.Component.HttpKernel.Exception;

namespace Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

public class ArgumentResolver(IEnumerable<IArgumentValueResolver> resolvers)
{
    private readonly IReadOnlyList<IArgumentValueResolver> _resolvers = resolvers as IReadOnlyList<IArgumentValueResolver> ?? [.. resolvers];

    public object?[] GetArguments(Request request, MethodInfo method, CancellationToken cancellationToken = default)
    {
        var parameters = method.GetParameters();
        var args = new object?[parameters.Length];

        for (var i = 0; i < parameters.Length; i++)
        {
            var param = parameters[i];

            if (param.ParameterType == typeof(CancellationToken))
            {
                args[i] = cancellationToken;
                continue;
            }

            var resolver = _resolvers.FirstOrDefault(r => r.Supports(request, param));

            if (resolver is not null)
            {
                args[i] = resolver.Resolve(request, param);
            }
            else if (param.HasDefaultValue)
            {
                args[i] = param.DefaultValue;
            }
            else if (ParameterNullabilityHelper.AllowsNull(param))
            {
                args[i] = null;
            }
            else
            {
                throw new ArgumentResolutionException(
                    param.Name ?? $"arg{i}",
                    $"Controller \"{method.DeclaringType?.Name}.{method.Name}\" requires parameter \"{param.Name}\" ({param.ParameterType.Name}), which could not be resolved.");
            }
        }

        return args;
    }
}