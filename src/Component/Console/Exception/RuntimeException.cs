namespace Orchestra.Component.Console.Exception;

public class RuntimeException : ConsoleException
{
    public RuntimeException(string message) : base(message) { }
    public RuntimeException(string message, System.Exception? innerException) : base(message, innerException) { }
}