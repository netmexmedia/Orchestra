namespace Orchestra.Component.Console.Exception;

public class CommandNotFoundException : RuntimeException
{
    public string CommandName { get; }
    public IReadOnlyList<string> Alternatives { get; }

    public CommandNotFoundException(string commandName, IReadOnlyList<string>? alternatives = null, System.Exception? innerException = null)
        : base(BuildMessage(commandName, alternatives), innerException)
    {
        CommandName = commandName;
        Alternatives = alternatives ?? [];
    }

    private static string BuildMessage(string commandName, IReadOnlyList<string>? alternatives)
    {
        var msg = $"Command \"{commandName}\" is not defined.";
        if (alternatives is { Count: > 0 })
        {
            msg += alternatives.Count == 1
                ? $" Did you mean this?\n    {alternatives[0]}"
                : $" Did you mean one of these?\n    {string.Join("\n    ", alternatives)}";
        }
        return msg;
    }
}