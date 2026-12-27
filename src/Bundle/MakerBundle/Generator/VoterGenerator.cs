namespace Orchestra.Bundle.MakerBundle.Generator;

public sealed class VoterGenerator(MakerOptions options)
{
    public async Task<GeneratorResult> GenerateAsync(
        string rawName,
        string? subjectType = null,
        CancellationToken cancellationToken = default)
    {
        var cleaned = rawName.Replace("Voter", "", StringComparison.OrdinalIgnoreCase);
        var baseName = MakerHelper.ToPascalCase(cleaned);
        var className = $"{baseName}Voter";
        var subject = string.IsNullOrWhiteSpace(subjectType) ? "object" : MakerHelper.ToPascalCase(subjectType);
        var prefix = MakerHelper.ToSnakeCase(baseName).ToUpperInvariant();

        var dir = Path.Combine(options.SrcDirectory, "Security", "Voter");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, $"{className}.cs");

        if (File.Exists(filePath))
            return GeneratorResult.Fail($"File already exists: {Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath)}");

        var entityUsing = subject != "object" ? $"using {options.RootNamespace}.Entity;\n" : string.Empty;

        var code = $$"""
                     using Orchestra.Component.Security.Authorization;
                     using Orchestra.Contracts.Security;
                     {{entityUsing}}
                     namespace {{options.RootNamespace}}.Security.Voter;

                     public sealed class {{className}} : Voter<{{subject}}>
                     {
                         public const string View = "{{prefix}}_VIEW";
                         public const string Edit = "{{prefix}}_EDIT";

                         protected override bool Supports(string attribute, object? subject)
                             => attribute is View or Edit && subject is {{subject}};

                         protected override bool VoteOnAttribute(string attribute, {{subject}} subject, IUser? user)
                         {
                             if (user is null)
                                 return false;

                             return attribute switch
                             {
                                 View => true,
                                 Edit => user.Roles.Contains("ROLE_ADMIN"),
                                 _ => false
                             };
                         }
                     }
                     """;

        await File.WriteAllTextAsync(filePath, code, cancellationToken);
        return GeneratorResult.Ok($"created: {Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath)}", filePath);
    }
}
