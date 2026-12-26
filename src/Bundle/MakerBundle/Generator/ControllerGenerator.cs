namespace Orchestra.Bundle.MakerBundle.Generator;

public sealed class ControllerGenerator(MakerOptions options)
{
    public async Task<GeneratorResult> GenerateAsync(string rawName, CancellationToken cancellationToken = default)
    {
        var baseName = MakerHelper.ToPascalCase(rawName);
        var className = $"{baseName}Controller";
        var routePrefix = $"/api/{MakerHelper.Pluralize(MakerHelper.ToKebabCase(baseName))}";

        var dir = Path.Combine(options.SrcDirectory, "Controller");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, $"{className}.cs");

        if (File.Exists(filePath))
            return GeneratorResult.Fail($"File already exists: {Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath)}");

        var code = $$"""
                     using Orchestra.Bundle.FrameworkBundle.Controller;
                     using Orchestra.Component.HttpFoundation;
                     using Orchestra.Component.Routing.Attribute;
                     using Orchestra.Contracts.Service;

                     namespace {{options.RootNamespace}}.Controller;

                     [AsController]
                     [Route("{{routePrefix}}")]
                     public class {{className}} : AbstractController
                     {
                         [Route("", methods: ["GET"])]
                         public JsonResponse Index() => Json(new
                         {
                             controller = "{{className}}",
                             path = "{{routePrefix}}"
                         });
                     }
                     """;

        await File.WriteAllTextAsync(filePath, code, cancellationToken);
        return GeneratorResult.Ok($"created: {Path.GetRelativePath(Directory.GetCurrentDirectory(), filePath)}", filePath);
    }
}