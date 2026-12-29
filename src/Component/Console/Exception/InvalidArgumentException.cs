namespace Orchestra.Component.Console.Exception;

public class InvalidArgumentException : RuntimeException
{
    public InvalidArgumentException(string message) : base(message) { }
}