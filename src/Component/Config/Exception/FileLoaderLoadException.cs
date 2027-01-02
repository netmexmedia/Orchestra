namespace Orchestra.Component.Config.Exception;

public class FileLoaderLoadException : InvalidOperationException, IConfigException
{
    public string Resource { get; }
    public string? SourceResource { get; }

    public FileLoaderLoadException(string resource, string? sourceResource = null, string? message = null, System.Exception? innerException = null)
        : base(BuildMessage(resource, sourceResource, message), innerException)
    {
        Resource = resource;
        SourceResource = sourceResource;
    }

    private static string BuildMessage(string resource, string? sourceResource, string? message)
    {
        var baseMsg = sourceResource is not null
            ? $"Cannot load resource \"{resource}\" imported from \"{sourceResource}\"."
            : $"Cannot load resource \"{resource}\".";

        return string.IsNullOrWhiteSpace(message) ? baseMsg : $"{baseMsg} {message}";
    }
}