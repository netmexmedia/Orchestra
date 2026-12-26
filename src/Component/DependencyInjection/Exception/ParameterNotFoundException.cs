namespace Orchestra.Component.DependencyInjection.Exception;

public class ParameterNotFoundException : InvalidOperationException, IDependencyInjectionException
{
    public string ParameterName { get; }

    public ParameterNotFoundException(string parameterName)
        : base($"Parameter \"{parameterName}\" is not defined in the Orchestra container.")
    {
        ParameterName = parameterName;
    }
}