using Orchestra.Component.Console.Helper;
using Orchestra.Component.Console.Input;
using Orchestra.Contracts.Console;
using Orchestra.Contracts.Console.Attribute;

namespace Orchestra.Component.Console.Commands;

[AsCommand("list", "List commands")]
public class ListCommand : Command
{
    public override void Configure()
    {
        AddArgument("namespace", InputArgumentMode.Optional, "The namespace name");
        AddOption("raw", null, InputOptionMode.ValueNone, "To output raw command list");
        AddOption("format", null, InputOptionMode.ValueRequired, "The output format (txt, json)", "txt");
        Help = "The <info>list</info> command lists all commands.";
    }

    public override Task<int> ExecuteAsync(IInput input, IOutput output, CancellationToken cancellationToken = default)
    {
        var descriptor = new DescriptorHelper();
        var format = input.GetOption("format")?.ToString() ?? "txt";
        var raw = input.GetOption("raw") is true;
        var ns = input.GetArgument("namespace")?.ToString();

        if (Application is not null)
            descriptor.Describe(output, Application, format, ns, raw);

        return Task.FromResult(Success);
    }
}