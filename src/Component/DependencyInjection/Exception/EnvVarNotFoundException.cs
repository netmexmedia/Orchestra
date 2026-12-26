namespace Orchestra.Component.DependencyInjection.Exception;

public class EnvVarNotFoundException : InvalidOperationException, IDependencyInjectionException
{
    public string VariableName { get; }

    public EnvVarNotFoundException(string variableName)
        : base($"Environment variable \"{variableName}\" is not set.")
    {
        VariableName = variableName;
    }
}