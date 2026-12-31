namespace Orchestra.Component.Filesystem.Exception;

public class FileNotFoundException : IOException
{
    public FileNotFoundException(
        string? message = null,
        int hResult = 0,
        System.Exception? innerException = null,
        string? path = null)
        : base(
            message ?? (path is null ? "File could not be found." : $"File \"{path}\" could not be found."),
            hResult,
            innerException,
            path)
    {
    }
}