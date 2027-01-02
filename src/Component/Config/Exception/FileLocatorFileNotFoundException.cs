namespace Orchestra.Component.Config.Exception;

public class FileLocatorFileNotFoundException : FileNotFoundException, IConfigException
{
    public IReadOnlyList<string> Paths { get; }

    public FileLocatorFileNotFoundException(string message, string? fileName = null, IEnumerable<string>? paths = null)
        : base(message, fileName)
    {
        Paths = paths?.ToList() ?? [];
    }

    public FileLocatorFileNotFoundException(string message, System.Exception innerException, string? fileName = null, IEnumerable<string>? paths = null)
        : base(message, fileName, innerException)
    {
        Paths = paths?.ToList() ?? [];
    }
}