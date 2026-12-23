using System.Reflection;
using Orchestra.Component.HttpFoundation;

namespace Orchestra.Component.HttpKernel.Controller.ArgumentResolver;

public class ArgumentResolver(IEnumerable<IArgumentValueResolver> resolvers)
{
    public object?[] GetArguments(Request request, MethodInfo method)
    {
        var parameters = method.GetParameters();
        var args = new object?[parameters.Length];

        for (var i = 0; i < parameters.Length; i++)
        {
            var param = parameters[i];
            var resolver = resolvers.FirstOrDefault(r => r.Supports(request, param));

            if (resolver is not null)
            {
                args[i] = resolver.Resolve(request, param);
            }
            else if (param.HasDefaultValue)
            {
                args[i] = param.DefaultValue;
            }
            else
            {
                throw new InvalidOperationException(
                    $"Controller \"{method.DeclaringType?.Name}.{method.Name}\" requires parameter \"{param.Name}\" ({param.ParameterType.Name}), which could not be resolved.");
            }
        }

        return args;
    }
}