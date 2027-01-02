using Orchestra.Component.Console.Helper;
using Orchestra.Component.Console.Input;
using Orchestra.Contracts.Console;
using Orchestra.Contracts.Console.Attribute;

namespace Orchestra.Component.Console.Commands;

[AsCommand("help", "Display help for a command")]
public class HelpCommand : Command
{
    public Command? TargetCommand { get; set; }

    public override void Configure()
    {
        AddArgument("command_name", InputArgumentMode.Optional, "The command name", "help");
        AddOption("format", null, InputOptionMode.ValueRequired, "The output format (txt, json)", "txt");
        AddOption("raw", null, InputOptionMode.ValueNone, "To output raw command help");
        Help = "The <info>help</info> command displays help for a given command.";
    }

    public override Task<int> ExecuteAsync(IInput input, IOutput output, CancellationToken cancellationToken = default)
    {
        var command = TargetCommand;
        if (command is null)
        {
            var name = input.GetArgument("command_name")?.ToString() ?? "help";
            command = Application?.Find(name) ?? this;
        }

        var descriptor = new DescriptorHelper();
        var format = input.GetOption("format")?.ToString() ?? "txt";
        var raw = input.GetOption("raw") is true;

        descriptor.Describe(output, command, format, raw: raw);
        TargetCommand = null;
        return Task.FromResult(Success);
    }
}