namespace Orchestra.Component.Config.Exception;

public class InvalidConfigurationException : InvalidOperationException, IConfigException
{
    public string Path { get; }

    public InvalidConfigurationException(string path, string message)
        : base(string.IsNullOrEmpty(path)
            ? message
            : $"Invalid configuration for path \"{path}\": {message}")
    {
        Path = path;
    }

    public InvalidConfigurationException(string path, string message, System.Exception innerException)
        : base(string.IsNullOrEmpty(path)
            ? message
            : $"Invalid configuration for path \"{path}\": {message}", innerException)
    {
        Path = path;
    }
}