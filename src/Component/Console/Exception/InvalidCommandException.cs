namespace Orchestra.Component.Console.Exception;

public class InvalidCommandException : InvalidOperationException, IConsoleException
{
    public InvalidCommandException(string message)
        : base(message)
    {
    }
}