namespace Orchestra.Component.Config.Exception;

public class ServiceConfigurationException : InvalidOperationException, IConfigException
{
    public string? ServiceKey { get; }

    public ServiceConfigurationException(string message, string? serviceKey = null)
        : base(message)
    {
        ServiceKey = serviceKey;
    }

    public ServiceConfigurationException(string message, System.Exception innerException, string? serviceKey = null)
        : base(message, innerException)
    {
        ServiceKey = serviceKey;
    }
}