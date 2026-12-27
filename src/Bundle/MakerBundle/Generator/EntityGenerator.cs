using System.Text;

namespace Orchestra.Bundle.MakerBundle.Generator;

public sealed class EntityGenerator(MakerOptions options)
{
    public async Task<GeneratorResult> GenerateAsync(
        string rawName,
        IReadOnlyList<PropertyDefinition> properties,
        bool generateRepository = false,
        CancellationToken cancellationToken = default)
    {
        var className = MakerHelper.ToPascalCase(rawName);
        var tableName = MakerHelper.Pluralize(MakerHelper.ToSnakeCase(className));
        var repoClassName = $"{className}Repository";

        var entityDir = Path.Combine(options.SrcDirectory, "Entity");
        Directory.CreateDirectory(entityDir);
        var entityPath = Path.Combine(entityDir, $"{className}.cs");

        var props = properties.Count > 0
            ? properties
            : [new PropertyDefinition("Name", "string", Required: true)];

        var sb = new StringBuilder();
        sb.AppendLine("using System.ComponentModel.DataAnnotations;");
        sb.AppendLine("using Orchestra.Bridge.EntityFrameworkCore;");
        if (generateRepository)
            sb.AppendLine($"using {options.RootNamespace}.Repository;");
        sb.AppendLine();
        sb.AppendLine($"namespace {options.RootNamespace}.Entity;");
        sb.AppendLine();
        sb.AppendLine(generateRepository
            ? $"[Entity(\"{tableName}\", repositoryClass: typeof({repoClassName}))]"
            : $"[Entity(\"{tableName}\")]");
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

        await File.WriteAllTextAsync(entityPath, sb.ToString(), cancellationToken);

        if (!generateRepository)
        {
            return GeneratorResult.Ok($"created: {Path.GetRelativePath(Directory.GetCurrentDirectory(), entityPath)}", entityPath);
        }

        var repoDir = Path.Combine(options.SrcDirectory, "Repository");
        Directory.CreateDirectory(repoDir);
        var repoPath = Path.Combine(repoDir, $"{repoClassName}.cs");

        if (!File.Exists(repoPath))
        {
            var repoCode = $$"""
                             using Orchestra.Bridge.EntityFrameworkCore;
                             using {{options.RootNamespace}}.Entity;

                             namespace {{options.RootNamespace}}.Repository;

                             public sealed class {{repoClassName}}(OrchestraEntityManager em) : EntityRepository<{{className}}>(em)
                             {
                             }
                             """;
            await File.WriteAllTextAsync(repoPath, repoCode, cancellationToken);
        }

        return GeneratorResult.Ok(
            $"created: {Path.GetRelativePath(Directory.GetCurrentDirectory(), entityPath)} & {Path.GetRelativePath(Directory.GetCurrentDirectory(), repoPath)}",
            entityPath,
            repoPath);
    }
}
