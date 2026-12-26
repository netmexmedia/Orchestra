namespace Orchestra.Component.HttpKernel.Exception;

public class ArgumentResolutionException(string parameterName, string message)
    : InvalidOperationException(message), IHttpKernelException
{
    public string ParameterName { get; } = parameterName;
}