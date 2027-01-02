namespace Orchestra.Component.Console.Exception;

public class ConsoleException : System.Exception, IConsoleException
{
    public ConsoleException(string message) : base(message) { }
    public ConsoleException(string message, System.Exception? innerException) : base(message, innerException) { }
}