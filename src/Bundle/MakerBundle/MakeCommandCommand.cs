using Orchestra.Component.Console;

namespace Orchestra.Bundle.MakerBundle;

[AsCommand("make:command", "Creates a new Orchestra console command class")]
public class MakeCommandCommand : Command
{
    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var cmdName = MakerHelper.Ask(input, 0, "Choose a command name (e.g. app:cleanup)", "app:my-task");
        var baseName = MakerHelper.ToPascalCase(cmdName);
        var className = $"{baseName}Command";

        var dir = Path.Combine(Directory.GetCurrentDirectory(), "Commands");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, $"{className}.cs");

        var code = $$"""
                     using Orchestra.Component.Console;
                     using Orchestra.Contracts.Service;

                     namespace App.Commands;

                     [AsCommand("{{cmdName}}", "Add a short description for your command")]
                     public class {{className}} : Command
                     {
                         public override void Configure()
                         {
                             AddArgument("arg1", required: false, description: "Argument description")
                                 .AddOption("option1", shortcut: "o", description: "Option description");
                         }

                         public override Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
                         {
                             var io = new OrchestraStyle(input, output);
                             var arg1 = input.GetArgument("arg1");

                             if (!string.IsNullOrEmpty(arg1))
                             {
                                 io.Note($"You passed an argument: {arg1}");
                             }

                             if (input.GetOption("option1"))
                             {
                                 io.Note("You passed --option1");
                             }

                             io.Success("You have a new command! Now make it your own! Pass --help to see your options.");
                             return Task.FromResult(Success);
                         }
                     }
                     """;

        await File.WriteAllTextAsync(filePath, code, cancellationToken);
        output.Success($"created: Commands/{className}.cs");
        return Success;
    }
}