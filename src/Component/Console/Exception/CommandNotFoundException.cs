namespace Orchestra.Component.Console.Exception;

public class CommandNotFoundException : InvalidOperationException, IConsoleException
{
    public string CommandName { get; }

    public CommandNotFoundException(string commandName)
        : base($"Command \"{commandName}\" is not defined.")
    {
        CommandName = commandName;
    }
}