using System.Text.RegularExpressions;

namespace Orchestra.Bundle.MakerBundle.Generator;

public sealed class CrudGenerator(MakerOptions options)
{
    public async Task<GeneratorResult> GenerateAsync(string rawEntityName, CancellationToken cancellationToken = default)
    {
        var entityName = MakerHelper.ToPascalCase(rawEntityName);
        var entityFile = Path.Combine(options.SrcDirectory, "Entity", $"{entityName}.cs");

        if (!File.Exists(entityFile))
        {
            return GeneratorResult.Fail(
                $"Entity not found at {Path.GetRelativePath(Directory.GetCurrentDirectory(), entityFile)}. Run 'make:entity {entityName}' first.");
        }

        var entitySource = await File.ReadAllTextAsync(entityFile, cancellationToken);
        var props = Regex.Matches(entitySource, @"public\s+(\w+)\s+(\w+)\s*\{\s*get;\s*set;\s*\}")
            .Select(m => new PropertyDefinition(m.Groups[2].Value, m.Groups[1].Value))
            .Where(p => !p.Name.Equals("Id", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var slug = MakerHelper.Pluralize(MakerHelper.ToKebabCase(entityName));
        var controllerFile = await WriteControllerAsync(entityName, slug, props, cancellationToken);
        var (indexFile, newFile) = await WriteViewsAsync(entityName, slug, props, cancellationToken);

        return GeneratorResult.Ok(
            $"created: {Path.GetRelativePath(Directory.GetCurrentDirectory(), controllerFile)} & views",
            controllerFile,
            indexFile,
            newFile);
    }

    private async Task<string> WriteControllerAsync(
        string entityName,
        string slug,
        IReadOnlyList<PropertyDefinition> props,
        CancellationToken cancellationToken)
    {
        var controllerDir = Path.Combine(options.SrcDirectory, "Controller");
        Directory.CreateDirectory(controllerDir);
        var controllerFile = Path.Combine(controllerDir, $"{entityName}Controller.cs");

        var assignments = string.Join("\n        ", props.Select(p =>
            p.Type switch
            {
                "int" => $"item.{p.Name} = request.Request.Get<int>(\"{p.Name}\");",
                "decimal" => $"item.{p.Name} = request.Request.Get<decimal>(\"{p.Name}\");",
                "bool" => $"item.{p.Name} = request.Request.Get<bool>(\"{p.Name}\");",
                _ => $"item.{p.Name} = request.Request.Get<string>(\"{p.Name}\") ?? string.Empty;"
            }));

        var controllerCode = $$"""
                               using Microsoft.EntityFrameworkCore;
                               using Orchestra.Bridge.EntityFrameworkCore;
                               using Orchestra.Bridge.Fluid;
                               using Orchestra.Bundle.FrameworkBundle.Controller;
                               using Orchestra.Component.HttpFoundation;
                               using Orchestra.Component.Routing.Attribute;
                               using Orchestra.Contracts.Service;
                               using {{options.RootNamespace}}.Entity;

                               namespace {{options.RootNamespace}}.Controller;

                               [AsController]
                               [Route("/{{slug}}")]
                               public class {{entityName}}Controller(OrchestraEntityManager em) : AbstractController
                               {
                                   [Route("", methods: ["GET"])]
                                   [Template("{{slug}}/index.html")]
                                   public async Task<object> Index() => new
                                   {
                                       items = await em.GetRepository<{{entityName}}>().ToListAsync(),
                                       flashes = Session.ConsumeFlashes()
                                   };

                                   [Route("/new", methods: ["GET"])]
                                   [Template("{{slug}}/new.html")]
                                   public object New() => new { };

                                   [Route("", methods: ["POST"])]
                                   public async Task<Response> Create(Request request)
                                   {
                                       var item = new {{entityName}}();
                                       {{assignments}}
                                       em.Persist(item);
                                       await em.FlushAsync();
                                       AddFlash("success", "{{entityName}} created.");
                                       return Redirect("/{{slug}}");
                                   }
                               }
                               """;

        await File.WriteAllTextAsync(controllerFile, controllerCode, cancellationToken);
        return controllerFile;
    }

    private async Task<(string IndexFile, string NewFile)> WriteViewsAsync(
        string entityName,
        string slug,
        IReadOnlyList<PropertyDefinition> props,
        CancellationToken cancellationToken)
    {
        var viewsDir = Path.Combine(options.TemplatesDirectory, slug);
        Directory.CreateDirectory(viewsDir);

        var headers = string.Join("", props.Select(p => $"<th>{p.Name}</th>"));
        var cells = string.Join("", props.Select(p => $"<td>{{{{ item.{p.Name} }}}}</td>"));
        var indexHtml = $$$"""
                           <!DOCTYPE html>
                           <html>
                           <head><title>{{{entityName}}} List</title></head>
                           <body>
                               <h1>{{{entityName}}} List</h1>
                               <p><a href="/{{{slug}}}/new">Create New</a></p>
                               <table border="1" cellpadding="6">
                                   <thead><tr><th>Id</th>{{{headers}}}</tr></thead>
                                   <tbody>
                                   {% for item in items %}
                                       <tr><td>{{ item.Id }}</td>{{{cells}}}</tr>
                                   {% endfor %}
                                   </tbody>
                               </table>
                           </body>
                           </html>
                           """;

        var inputs = string.Join("\n        ", props.Select(p =>
            $"<div><label>{p.Name}: <input name=\"{p.Name}\" /></label></div>"));
        var newHtml = $$"""
                        <!DOCTYPE html>
                        <html>
                        <head><title>New {{entityName}}</title></head>
                        <body>
                            <h1>Create {{entityName}}</h1>
                            <form method="post" action="/{{slug}}">
                                {{inputs}}
                                <button type="submit">Save</button>
                            </form>
                        </body>
                        </html>
                        """;

        var indexFile = Path.Combine(viewsDir, "index.html");
        var newFile = Path.Combine(viewsDir, "new.html");

        await File.WriteAllTextAsync(indexFile, indexHtml, cancellationToken);
        await File.WriteAllTextAsync(newFile, newHtml, cancellationToken);

        return (indexFile, newFile);
    }
}
