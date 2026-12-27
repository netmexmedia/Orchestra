namespace Orchestra.Bundle.MakerBundle.Generator;

public sealed class MessageGenerator(MakerOptions options)
{
    public async Task<GeneratorResult> GenerateAsync(
        string rawName,
        bool isAsync = true,
        CancellationToken cancellationToken = default)
    {
        var cleaned = rawName.Replace("Handler", "", StringComparison.OrdinalIgnoreCase);
        var messageName = MakerHelper.ToPascalCase(cleaned);
        var handlerName = $"{messageName}Handler";

        var msgDir = Path.Combine(options.SrcDirectory, "Message");
        var handlerDir = Path.Combine(options.SrcDirectory, "MessageHandler");
        Directory.CreateDirectory(msgDir);
        Directory.CreateDirectory(handlerDir);

        var msgFile = Path.Combine(msgDir, $"{messageName}.cs");
        var handlerFile = Path.Combine(handlerDir, $"{handlerName}.cs");

        if (File.Exists(msgFile))
            return GeneratorResult.Fail($"File already exists: {Path.GetRelativePath(Directory.GetCurrentDirectory(), msgFile)}");

        var msgCode = $$"""
                        namespace {{options.RootNamespace}}.Message;

                        public sealed record {{messageName}}(Guid Id);
                        """;

        var asyncArg = isAsync ? "async: true" : "async: false";
        var handlerCode = $$"""
                            using Orchestra.Contracts.Messenger;
                            using {{options.RootNamespace}}.Message;

                            namespace {{options.RootNamespace}}.MessageHandler;

                            [AsMessageHandler({{asyncArg}})]
                            public sealed class {{handlerName}}
                            {
                                public Task InvokeAsync({{messageName}} message, CancellationToken cancellationToken = default)
                                {
                                    // Handle {{messageName}}
                                    return Task.CompletedTask;
                                }
                            }
                            """;

        await File.WriteAllTextAsync(msgFile, msgCode, cancellationToken);
        await File.WriteAllTextAsync(handlerFile, handlerCode, cancellationToken);

        return GeneratorResult.Ok(
            $"created: {Path.GetRelativePath(Directory.GetCurrentDirectory(), msgFile)} & {Path.GetRelativePath(Directory.GetCurrentDirectory(), handlerFile)}",
            msgFile,
            handlerFile);
    }
}
