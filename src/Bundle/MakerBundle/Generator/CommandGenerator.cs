namespace Orchestra.Bundle.MakerBundle.Generator;

public sealed class CommandGenerator(MakerOptions options)
{
    public async Task<GeneratorResult> GenerateAsync(string commandName, CancellationToken cancellationToken = default)
    {
        var pascal = MakerHelper.ToPascalCase(commandName.Replace(':', '_').Replace('-', '_'));
        var className = pascal.EndsWith("Command", StringComparison.Ordinal) ? pascal : $"{pascal}Command";

        var dir = Path.Combine(options.SrcDirectory, "Command");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, $"{className}.cs");

        if (File.Exists(filePath))
            return GeneratorResult.Fail($"File already exists: {Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath)}");

        var code = $$"""
                     using Orchestra.Component.Console;
                     using Orchestra.Contracts.Service;

                     namespace {{options.RootNamespace}}.Command;

                     [AsCommand("{{commandName}}", "Describe what your command does")]
                     public class {{className}} : Component.Console.Command
                     {
                         public override Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
                         {
                             var io = new OrchestraStyle(input, output);
                             io.Success("Command {{commandName}} executed!");
                             return Task.FromResult(Success);
                         }
                     }
                     """;

        await File.WriteAllTextAsync(filePath, code, cancellationToken);
        return GeneratorResult.Ok($"created: {Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath)}", filePath);
    }
}