namespace Orchestra.Component.Console.Exception;

public class InvalidCommandException : LogicException
{
    public InvalidCommandException(string message) : base(message) { }
}