using System.Reflection;
using Orchestra.Bridge.EntityFrameworkCore;
using Orchestra.Component.Console;
using Orchestra.Contracts.Service;

namespace Orchestra.Bundle.MakerBundle;

[AsCommand("make:crud", "Generates full HTML CRUD controller and Fluid templates for an existing [Entity]")]
public class MakeCrudCommand : Command
{
    public override void Configure()
    {
        AddArgument("entity", required: false, description: "The name of the [Entity] class (e.g. Category)");
    }

    public override async Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var io = new OrchestraStyle(input, output);
        var rawName = MakerHelper.Ask(input, 0, "The name of the entity class to create CRUD for (e.g. Category)", "Category");
        var entityName = MakerHelper.ToPascalCase(rawName);

        var entityType = AppDomain.CurrentDomain.GetAssemblies()
            .SelectMany(a =>
            {
                try { return a.GetTypes(); }
                catch { return []; }
            })
            .FirstOrDefault(t => t.Name.Equals(entityName, StringComparison.OrdinalIgnoreCase)
                                 && t.GetCustomAttribute<EntityAttribute>() is not null);

        if (entityType is null)
        {
            io.Error($"Entity \"{entityName}\" with [Entity] attribute was not found. Create it first with make:entity.");
            return Failure;
        }

        var props = entityType.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetCustomAttribute<IdAttribute>() is null && p.CanWrite)
            .ToList();

        var pluralKebab = MakerHelper.Pluralize(MakerHelper.ToKebabCase(entityName));
        var routePrefix = $"/admin/{pluralKebab}";
        var controllerName = $"{entityName}CrudController";

        var entityUsing = !string.IsNullOrWhiteSpace(entityType.Namespace)
            ? $"using {entityType.Namespace};{Environment.NewLine}"
            : string.Empty;

        var assignLines = string.Join(Environment.NewLine, props.Select(p =>
        {
            var fieldKey = p.Name.ToLowerInvariant();
            return p.PropertyType == typeof(string)
                ? $"        item.{p.Name} = request.Post.Get<string>(\"{fieldKey}\") ?? string.Empty;"
                : $"        item.{p.Name} = ({p.PropertyType.Name})Convert.ChangeType(request.Post.Get<string>(\"{fieldKey}\") ?? \"0\", typeof({p.PropertyType.Name}));";
        }));

        var controllerCode = $$"""
            {{entityUsing}}using Orchestra.Bridge.EntityFrameworkCore;
            using Orchestra.Bridge.Fluid;
            using Orchestra.Bundle.FrameworkBundle.Controller;
            using Orchestra.Component.HttpFoundation;
            using Orchestra.Component.Routing;
            using Orchestra.Contracts.Service;

            namespace App.Controller;

            [AsController]
            [Route("{{routePrefix}}")]
            public class {{controllerName}} : AbstractController
            {
                [Route("", methods: ["GET"])]
                [Template("{{pluralKebab}}/index.html")]
                public object Index(OrchestraEntityManager em) => new
                {
                    title = "{{MakerHelper.Pluralize(entityName)}}",
                    items = em.GetRepository<{{entityName}}>().ToList(),
                    flashes = Session.ConsumeFlashes()
                };

                [Route("/new", methods: ["GET"])]
                [Template("{{pluralKebab}}/form.html")]
                public object NewForm() => new
                {
                    title = "Create {{entityName}}",
                    action = "{{routePrefix}}/new",
                    item = new {{entityName}}()
                };

                [Route("/new", methods: ["POST"])]
                public async Task<Response> Create(Request request, OrchestraEntityManager em)
                {
                    var item = new {{entityName}}();
            {{assignLines}}
                    em.Persist(item);
                    await em.FlushAsync();
                    AddFlash("success", "{{entityName}} created successfully!");
                    return Redirect("{{routePrefix}}");
                }

                [Route("/{id<\\d+>}/edit", methods: ["GET"])]
                [Template("{{pluralKebab}}/form.html")]
                public object EditForm({{entityName}} item) => new
                {
                    title = "Edit {{entityName}}",
                    action = $"{{routePrefix}}/{item.Id}/edit",
                    item
                };

                [Route("/{id<\\d+>}/edit", methods: ["POST"])]
                public async Task<Response> Update({{entityName}} item, Request request, OrchestraEntityManager em)
                {
            {{assignLines}}
                    await em.FlushAsync();
                    AddFlash("success", "{{entityName}} updated!");
                    return Redirect("{{routePrefix}}");
                }

                [Route("/{id<\\d+>}/delete", methods: ["POST"])]
                public async Task<Response> Delete({{entityName}} item, OrchestraEntityManager em)
                {
                    em.Remove(item);
                    await em.FlushAsync();
                    AddFlash("success", "{{entityName}} deleted.");
                    return Redirect("{{routePrefix}}");
                }
            }
            """;

        var tableHeaders = string.Join("\n            ", props.Select(p => $"<th>{p.Name}</th>"));
        var tableCells = string.Join("\n            ", props.Select(p => $"<td>{{{{ item.{p.Name} }}}}</td>"));

        var indexHtml = $$$"""
            <!DOCTYPE html>
            <html lang="en">
            <head><meta charset="utf-8" /><title>{{ title }}</title></head>
            <body style="font-family:system-ui,sans-serif;max-width:860px;margin:2rem auto;">
                <h1>{{ title }}</h1>
                {% for msg in flashes.success %}<div style="background:#dcfce7;color:#166534;padding:.75rem;border-radius:6px;margin-bottom:1rem;">{{ msg }}</div>{% endfor %}
                <p><a href="{{{routePrefix}}}/new">+ Create New {{{entityName}}}</a></p>
                <table border="1" cellpadding="8" cellspacing="0" style="width:100%;border-collapse:collapse;">
                    <thead><tr><th>Id</th>{{{tableHeaders}}}<th>Actions</th></tr></thead>
                    <tbody>
                    {% for item in items %}
                        <tr>
                            <td>{{ item.Id }}</td>
                            {{{tableCells}}}
                            <td>
                                <a href="{{{routePrefix}}}/{{ item.Id }}/edit">Edit</a>
                                <form method="post" action="{{{routePrefix}}}/{{ item.Id }}/delete" style="display:inline;">
                                    <button type="submit">Delete</button>
                                </form>
                            </td>
                        </tr>
                    {% endfor %}
                    </tbody>
                </table>
            </body>
            </html>
            """;

        var formInputs = string.Join("\n        ", props.Select(p =>
            $"<label style=\"display:block;margin-bottom:.75rem;\">{p.Name}<br/><input name=\"{p.Name.ToLowerInvariant()}\" value=\"{{{{ item.{p.Name} }}}}\" style=\"width:100%;padding:.5rem;\" /></label>"));

        var formHtml = $$$"""
            <!DOCTYPE html>
            <html lang="en">
            <head><meta charset="utf-8" /><title>{{ title }}</title></head>
            <body style="font-family:system-ui,sans-serif;max-width:520px;margin:2rem auto;">
                <h1>{{ title }}</h1>
                <form method="post" action="{{ action }}">
                    {{{formInputs}}}
                    <button type="submit" style="padding:.6rem 1.2rem;">Save</button>
                    <a href="{{{routePrefix}}}" style="margin-left:1rem;">Cancel</a>
                </form>
            </body>
            </html>
            """;

        var ctrlDir = Path.Combine(Directory.GetCurrentDirectory(), "Controller");
        var tplDir = Path.Combine(Directory.GetCurrentDirectory(), "templates", pluralKebab);
        Directory.CreateDirectory(ctrlDir);
        Directory.CreateDirectory(tplDir);

        await File.WriteAllTextAsync(Path.Combine(ctrlDir, $"{controllerName}.cs"), controllerCode, cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(tplDir, "index.html"), indexHtml, cancellationToken);
        await File.WriteAllTextAsync(Path.Combine(tplDir, "form.html"), formHtml, cancellationToken);

        io.Success($"created: Controller/{controllerName}.cs");
        io.Success($"created: templates/{pluralKebab}/index.html");
        io.Success($"created: templates/{pluralKebab}/form.html");
        return Success;
    }
}
