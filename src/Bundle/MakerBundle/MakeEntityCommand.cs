using Orchestra.Component.Console;

namespace Orchestra.Bundle.MakerBundle;

[AsCommand("make:entity", "Creates a new Doctrine-style [Entity] class with interactive properties")]
public class MakeEntityCommand : Command
{
    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var rawName = MakerHelper.Ask(input, 0, "Class name of the entity to create (e.g. Product)", "Product");
        var className = MakerHelper.ToPascalCase(rawName);
        var tableName = $"{MakerHelper.ToKebabCase(className).Replace('-', '_')}s";

        var properties = new List<string>();
        while (true)
        {
            System.Console.Write(" New property name (press <return> to stop adding fields): ");
            var propRaw = System.Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(propRaw))
                break;

            var propName = MakerHelper.ToPascalCase(propRaw);
            System.Console.Write(" Field type (string, int, decimal, bool, DateTime) [string]: ");
            var fieldType = System.Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(fieldType)) fieldType = "string";

            var defaultInit = fieldType == "string" ? " = string.Empty;" : "";
            var colAttr = fieldType == "string" ? "[Column(length: 255)]" : "[Column]";

            properties.Add($$"""
                    {{colAttr}}
                    public {{fieldType}} {{propName}} { get; set; }{{defaultInit}}
                """);
        }

        var dir = Path.Combine(Directory.GetCurrentDirectory(), "Entity");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, $"{className}.cs");

        var code = $$"""
            using Orchestra.Bridge.EntityFrameworkCore;

            namespace App.Entity;

            [Entity(tableName: "{{tableName}}")]
            public class {{className}}
            {
                [Id, GeneratedValue]
                public int Id { get; set; }

            {{string.Join(Environment.NewLine + Environment.NewLine, properties)}}
            }
            """;

        await File.WriteAllTextAsync(filePath, code, cancellationToken);
        output.Success($"created: Entity/{className}.cs");
        output.WriteLine("Next: Run \"doctrine:migrations:diff\" and \"doctrine:migrations:migrate\" to update your database!");
        return Success;
    }
}