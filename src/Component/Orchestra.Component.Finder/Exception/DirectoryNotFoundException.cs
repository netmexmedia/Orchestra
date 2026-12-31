namespace Orchestra.Component.Finder.Exception;

public class DirectoryNotFoundException : System.IO.DirectoryNotFoundException, IException
{
    public DirectoryNotFoundException()
    {
    }

    public DirectoryNotFoundException(string message)
        : base(message)
    {
    }

    public DirectoryNotFoundException(string message, System.Exception innerException)
        : base(message, innerException)
    {
    }
}