using Orchestra.Component.Console.Input;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Descriptor;

public class TextDescriptor : IDescriptor
{
    public void Describe(IOutput output, object target, string? describedNamespace = null, bool raw = false)
    {
        switch (target)
        {
            case InputArgument argument:
                DescribeInputArgument(output, argument);
                break;
            case InputOption option:
                DescribeInputOption(output, option);
                break;
            case InputDefinition definition:
                DescribeInputDefinition(output, definition);
                break;
            case Command command:
                DescribeCommand(output, command);
                break;
            case ConsoleApplication application:
                DescribeApplication(output, application, describedNamespace, raw);
                break;
        }
    }

    private static void DescribeInputArgument(IOutput output, InputArgument argument)
    {
        var defaultText = argument.DefaultValue is not null ? $" <comment>[default: {FormatDefault(argument.DefaultValue)}]</comment>" : string.Empty;
        output.WriteLine($"  <info>{argument.Name,-20}</info> {argument.Description}{defaultText}");
    }

    private static void DescribeInputOption(IOutput output, InputOption option)
    {
        var shortcut = string.IsNullOrEmpty(option.Shortcut) ? "    " : $"-{option.Shortcut}, ";
        var value = option.AcceptValue ? $"={option.Name.ToUpperInvariant()}" : string.Empty;
        var flag = $"{shortcut}--{option.Name}{value}";
        var defaultText = option.AcceptValue && option.DefaultValue is not null
            ? $" <comment>[default: {FormatDefault(option.DefaultValue)}]</comment>"
            : string.Empty;
        output.WriteLine($"  <info>{flag,-26}</info> {option.Description}{defaultText}");
    }

    private static void DescribeInputDefinition(IOutput output, InputDefinition definition)
    {
        if (definition.Arguments.Count > 0)
        {
            output.WriteLine("<comment>Arguments:</comment>");
            foreach (var arg in definition.Arguments.Values)
                DescribeInputArgument(output, arg);
            output.WriteLine();
        }

        if (definition.Options.Count > 0)
        {
            output.WriteLine("<comment>Options:</comment>");
            foreach (var opt in definition.Options.Values)
                DescribeInputOption(output, opt);
        }
    }

    private static void DescribeCommand(IOutput output, Command command)
    {
        command.MergeApplicationDefinition(mergeArgs: false);

        if (!string.IsNullOrWhiteSpace(command.Description))
        {
            output.WriteLine("<comment>Description:</comment>");
            output.WriteLine($"  {command.Description}");
            output.WriteLine();
        }

        output.WriteLine("<comment>Usage:</comment>");
        foreach (var usage in command.GetUsages())
            output.WriteLine($"  {usage}");
        output.WriteLine();

        DescribeInputDefinition(output, command.Definition);

        if (!string.IsNullOrWhiteSpace(command.Help))
        {
            output.WriteLine();
            output.WriteLine("<comment>Help:</comment>");
            output.WriteLine($"  {command.Help}");
        }
    }

    private static void DescribeApplication(IOutput output, ConsoleApplication application, string? describedNamespace, bool raw)
    {
        var commands = application.All(describedNamespace)
            .Values
            .Where(c => !c.Hidden)
            .Distinct()
            .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (raw)
        {
            foreach (var cmd in commands)
                output.WriteLine($"{cmd.Name} {cmd.Description}".TrimEnd());
            return;
        }

        output.WriteLine($"<info>{application.Name}</info> version <comment>{application.Version}</comment>");
        output.WriteLine();
        output.WriteLine("<comment>Usage:</comment>");
        output.WriteLine("  command [options] [arguments]");
        output.WriteLine();

        DescribeInputDefinition(output, application.Definition);
        output.WriteLine();
        output.WriteLine("<comment>Available commands:</comment>");

        var grouped = commands.GroupBy(c => c.Name.Contains(':') ? c.Name[..c.Name.IndexOf(':')] : string.Empty);
        foreach (var group in grouped.OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase))
        {
            if (!string.IsNullOrEmpty(group.Key))
                output.WriteLine($" <comment>{group.Key}</comment>");

            foreach (var cmd in group)
            {
                var aliases = cmd.Aliases.Count > 0 ? $" [{string.Join("|", cmd.Aliases)}]" : string.Empty;
                output.WriteLine($"  <info>{cmd.Name,-28}</info> {cmd.Description}{aliases}");
            }
        }
    }

    private static string FormatDefault(object value)
        => value is IEnumerable<string> list ? $"[{string.Join(", ", list)}]" : value.ToString() ?? string.Empty;
}
