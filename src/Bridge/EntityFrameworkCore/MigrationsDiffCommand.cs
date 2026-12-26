using Microsoft.EntityFrameworkCore;
using Orchestra.Component.Console;
using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;

namespace Orchestra.Bridge.EntityFrameworkCore;

[AsCommand("ef:migrations:diff", "Generates a new Version*.cs migration from your [Entity] models")]
public class MigrationsDiffCommand(OrchestraEntityManager em) : Command
{
    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var version = DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        var className = $"Version{version}";
        var migrationsDir = Path.Combine(Directory.GetCurrentDirectory(), "Migrations");
        Directory.CreateDirectory(migrationsDir);

        var rawScript = em.Database.GenerateCreateScript();
        var statements = rawScript
            .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .ToList();

        var upLines = statements.Select(stmt =>
        {
            var singleLine = string.Join(" ", stmt.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim()));
            var escaped = singleLine.Replace("\"", "\\\"");
            return $"        AddSql(\"{escaped};\");";
        });

        // Auto-generate DROP TABLE statements for Down()
        var downLines = statements
            .Where(s => s.StartsWith("CREATE TABLE", StringComparison.OrdinalIgnoreCase))
            .Select(s =>
            {
                var afterTable = s["CREATE TABLE".Length..].Trim();
                var tableName = afterTable.Split([' ', '('], StringSplitOptions.RemoveEmptyEntries)[0];
                var escaped = tableName.Replace("\"", "\\\"");
                return $"        AddSql(\"DROP TABLE IF EXISTS {escaped};\");";
            })
            .Reverse();

        var code = $$"""
            using Orchestra.Bridge.EntityFrameworkCore;

            namespace App.Migrations;

            public sealed class {{className}} : AbstractMigration
            {
                public override string Description => "Auto-generated schema migration";

                public override void Up()
                {
            {{string.Join(Environment.NewLine, upLines)}}
                }

                public override void Down()
                {
            {{string.Join(Environment.NewLine, downLines)}}
                }
            }
            """;

        var filePath = Path.Combine(migrationsDir, $"{className}.cs");
        await File.WriteAllTextAsync(filePath, code, cancellationToken);

        output.Success($"Generated new migration class: Migrations/{className}.cs");
        return Success;
    }
}
