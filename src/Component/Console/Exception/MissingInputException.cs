namespace Orchestra.Component.Console.Exception;

public class MissingInputException : InvalidOperationException, IConsoleException
{
    public string ArgumentName { get; }

    public MissingInputException(string argumentName)
        : base($"Not enough arguments (missing: \"{argumentName}\").")
    {
        ArgumentName = argumentName;
    }
}