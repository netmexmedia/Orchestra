using Orchestra.Component.Console;

namespace Orchestra.Bundle.MakerBundle;

[AsCommand("make:controller", "Creates a new Symfony-style AbstractController class")]
public class MakeControllerCommand : Command
{
    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var rawName = MakerHelper.Ask(input, 0, "Choose a name for your controller class (e.g. CategoryController)", "CategoryController");
        var baseName = MakerHelper.ToPascalCase(rawName);
        var className = $"{baseName}Controller";
        var routePrefix = $"/api/{MakerHelper.Pluralize(MakerHelper.ToKebabCase(baseName))}";

        var dir = Path.Combine(Directory.GetCurrentDirectory(), "Controller");
        Directory.CreateDirectory(dir);
        var filePath = Path.Combine(dir, $"{className}.cs");

        if (File.Exists(filePath))
        {
            output.Error($"File already exists: Controller/{className}.cs");
            return Failure;
        }

        var code = $$"""
                     using Orchestra.Bundle.FrameworkBundle.Controller;
                     using Orchestra.Component.HttpFoundation;
                     using Orchestra.Component.Routing;
                     using Orchestra.Contracts.Service;

                     namespace App.Controller;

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
        output.Success($"created: Controller/{className}.cs");
        return Success;
    }
}