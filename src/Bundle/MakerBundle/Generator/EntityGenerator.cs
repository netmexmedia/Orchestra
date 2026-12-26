using System.Text;

namespace Orchestra.Bundle.MakerBundle.Generator;

public sealed class EntityGenerator(MakerOptions options)
{
    public async Task<GeneratorResult> GenerateAsync(
        string rawName,
        IReadOnlyList<PropertyDefinition> properties,
        CancellationToken cancellationToken = default)
    {
        var className = MakerHelper.ToPascalCase(rawName);
        var tableName = MakerHelper.Pluralize(MakerHelper.ToSnakeCase(className));

        var dir = Path.Combine(options.SrcDirectory, "Entity");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, $"{className}.cs");

        var props = properties.Count > 0
            ? properties
            : [new PropertyDefinition("Name", "string", Required: true)];

        var sb = new StringBuilder();
        sb.AppendLine("using System.ComponentModel.DataAnnotations;");
        sb.AppendLine("using Orchestra.Bridge.EntityFrameworkCore;");
        sb.AppendLine();
        sb.AppendLine($"namespace {options.RootNamespace}.Entity;");
        sb.AppendLine();
        sb.AppendLine($"[Entity(\"{tableName}\")]");
        sb.AppendLine($"public class {className}");
        sb.AppendLine("{");
        sb.AppendLine("    [Id]");
        sb.AppendLine("    [GeneratedValue]");
        sb.AppendLine("    public int Id { get; set; }");

        foreach (var prop in props)
        {
            sb.AppendLine();
            if (prop.Required)
                sb.AppendLine("    [Required]");
            sb.AppendLine($"    [Column(\"{MakerHelper.ToSnakeCase(prop.Name)}\")]");
            var defaultInit = prop.Type == "string" ? " = string.Empty;" : string.Empty;
            sb.AppendLine($"    public {prop.Type} {prop.Name} {{ get; set; }}{defaultInit}");
        }

        sb.AppendLine("}");

        await File.WriteAllTextAsync(filePath, sb.ToString(), cancellationToken);
        return GeneratorResult.Ok($"created: {Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath)}", filePath);
    }
}
