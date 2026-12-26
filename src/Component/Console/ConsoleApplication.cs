using System.Reflection;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Exception;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Component.Console;

public class ConsoleApplication(
    string appName = ConsoleConstants.DefaultAppName,
    string version = ConsoleConstants.DefaultVersion)
{
    private readonly Dictionary<string, Command> _commands = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyDictionary<string, Command> Commands => _commands;

    public void Add(Command command)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.Name) &&
            command.GetType().GetCustomAttribute<AsCommandAttribute>() is { } attr)
        {
            command.Name = attr.Name;
            if (string.IsNullOrWhiteSpace(command.Description))
                command.Description = attr.Description;
        }

        if (string.IsNullOrWhiteSpace(command.Name))
            throw new InvalidCommandException($"Command \"{command.GetType().Name}\" must have a non-empty Name.");

        command.Configure();
        _commands[command.Name] = command;
    }

    public Task<int> RunAsync(string[] args, CancellationToken cancellationToken = default)
        => RunAsync(args, new ConsoleOutput(), cancellationToken);

    public async Task<int> RunAsync(string[] args, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        if (args.Length == 0 || args[0] is ConsoleConstants.ListCommand or ConsoleConstants.HelpLongOption or ConsoleConstants.HelpShortOption)
        {
            PrintCommandList(output);
            return Command.Success;
        }

        var commandName = args[0];
        if (!_commands.TryGetValue(commandName, out var command))
        {
            output.Error($"Command \"{commandName}\" is not defined.");
            PrintCommandList(output);
            return Command.Failure;
        }

        var rawArgs = args[1..];
        if (rawArgs.Any(a => a is ConsoleConstants.HelpLongOption or ConsoleConstants.HelpShortOption))
        {
            PrintCommandHelp(command, output);
            return Command.Success;
        }

        try
        {
            var input = new ConsoleInput(rawArgs, command.ArgumentDefinitions, command.OptionDefinitions);
            return await command.ExecuteAsync(input, output, cancellationToken);
        }
        catch (System.Exception ex)
        {
            output.Error(ex.Message);
            return Command.Failure;
        }
    }

    private static void PrintCommandHelp(Command command, ConsoleOutput output)
    {
        output.WriteLine($"Description:\n  {command.Description}\n");
        var usageArgs = string.Join(" ", command.ArgumentDefinitions.Select(a => a.Required ? $"<{a.Name}>" : $"[<{a.Name}>]"));
        output.WriteLine($"Usage:\n  {command.Name} [options] {usageArgs}".TrimEnd());

        if (command.ArgumentDefinitions.Count > 0)
        {
            output.WriteLine("\nArguments:");
            foreach (var arg in command.ArgumentDefinitions)
                output.WriteLine($"  {arg.Name,-20} {arg.Description}");
        }

        if (command.OptionDefinitions.Count > 0)
        {
            output.WriteLine("\nOptions:");
            foreach (var opt in command.OptionDefinitions)
            {
                var flag = opt.Shortcut is not null ? $"-{opt.Shortcut}, --{opt.Name}" : $"    --{opt.Name}";
                output.WriteLine($"  {flag,-20} {opt.Description}");
            }
        }
    }

    private void PrintCommandList(ConsoleOutput output)
    {
        output.WriteLine($"{appName} {version}");
        output.WriteLine();
        output.WriteLine("Available commands:");

        foreach (var cmd in _commands.Values.OrderBy(c => c.Name))
        {
            output.WriteLine($"  {cmd.Name,-28} {cmd.Description}");
        }
    }
}
