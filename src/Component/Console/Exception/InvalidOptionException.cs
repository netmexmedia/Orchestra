namespace Orchestra.Component.Console.Exception;

public class InvalidOptionException : RuntimeException
{
    public InvalidOptionException(string message) : base(message) { }
}