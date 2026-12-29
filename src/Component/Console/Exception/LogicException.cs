namespace Orchestra.Component.Console.Exception;

public class LogicException : ConsoleException
{
    public LogicException(string message) : base(message) { }
    public LogicException(string message, System.Exception? innerException) : base(message, innerException) { }
}