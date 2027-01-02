namespace Orchestra.Component.DependencyInjection.Exception;

public class ParameterCircularReferenceException : InvalidOperationException, IDependencyInjectionException
{
    public IReadOnlyList<string> Parameters { get; }

    public ParameterCircularReferenceException(IReadOnlyList<string> parameters)
        : base($"Circular reference detected for parameter \"{parameters[0]}\": {string.Join(" -> ", parameters)}.")
    {
        Parameters = parameters;
    }
}