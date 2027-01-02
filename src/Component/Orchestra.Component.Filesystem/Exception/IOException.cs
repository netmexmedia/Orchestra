namespace Orchestra.Component.Filesystem.Exception;

public class IOException : System.IO.IOException, IException
{
    public string? Path { get; }

    public IOException(string message, int hResult = 0, System.Exception? innerException = null, string? path = null)
        : base(message, innerException)
    {
        if (hResult != 0)
        {
            HResult = hResult;
        }

        Path = path;
    }
}