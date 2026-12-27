namespace Orchestra.Component.HttpFoundation.Exception;

public class FileNotFoundHttpFoundationException : HttpFoundationException
{
    public string FilePath { get; }

    public FileNotFoundHttpFoundationException(string filePath)
        : base($"The file \"{filePath}\" does not exist.")
    {
        FilePath = filePath;
    }
}