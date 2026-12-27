namespace Orchestra.Bundle.MakerBundle.Generator;

public sealed class ValidatorGenerator(MakerOptions options)
{
    public async Task<GeneratorResult> GenerateAsync(string rawName, CancellationToken cancellationToken = default)
    {
        var cleaned = rawName.Replace("Attribute", "", StringComparison.OrdinalIgnoreCase)
            .Replace("Validator", "", StringComparison.OrdinalIgnoreCase);
        var baseName = MakerHelper.ToPascalCase(cleaned);
        var className = $"{baseName}Attribute";

        var dir = Path.Combine(options.SrcDirectory, "Validator");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, $"{className}.cs");

        if (File.Exists(filePath))
            return GeneratorResult.Fail($"File already exists: {Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath)}");

        var code = $$"""
                     using System.ComponentModel.DataAnnotations;

                     namespace {{options.RootNamespace}}.Validator;

                     [AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
                     public sealed class {{className}} : ValidationAttribute
                     {
                         public {{className}}()
                             : base("The value for {0} is not valid.")
                         {
                         }

                         public override bool IsValid(object? value)
                         {
                             if (value is null)
                                 return true;

                             return value is string str && !string.IsNullOrWhiteSpace(str);
                         }
                     }
                     """;

        await File.WriteAllTextAsync(filePath, code, cancellationToken);
        return GeneratorResult.Ok($"created: {Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath)}", filePath);
    }
}