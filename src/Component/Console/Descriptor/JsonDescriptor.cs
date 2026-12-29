using System.Text.Json;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Descriptor;

public class JsonDescriptor : IDescriptor
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public void Describe(IOutput output, object target, string? describedNamespace = null, bool raw = false)
    {
        object payload = target switch
        {
            Command cmd => SerializeCommand(cmd),
            ConsoleApplication app => SerializeApplication(app, describedNamespace),
            _ => new { type = target.GetType().Name }
        };

        output.WriteLine(JsonSerializer.Serialize(payload, SerializerOptions));
    }

    private static object SerializeCommand(Command cmd)
    {
        cmd.MergeApplicationDefinition(mergeArgs: false);
        return new
        {
            name = cmd.Name,
            description = cmd.Description,
            aliases = cmd.Aliases,
            hidden = cmd.Hidden,
            usages = cmd.GetUsages(),
            arguments = cmd.Definition.Arguments.Values.Select(a => new
            {
                name = a.Name,
                required = a.IsRequired,
                isArray = a.IsArray,
                description = a.Description,
                defaultValue = a.DefaultValue
            }),
            options = cmd.Definition.Options.Values.Select(o => new
            {
                name = o.Name,
                shortcut = o.Shortcut,
                acceptValue = o.AcceptValue,
                isValueRequired = o.IsValueRequired,
                isArray = o.IsArray,
                isNegatable = o.IsNegatable,
                description = o.Description,
                defaultValue = o.DefaultValue
            })
        };
    }

    private static object SerializeApplication(ConsoleApplication app, string? describedNamespace)
    {
        var commands = app.All(describedNamespace)
            .Values
            .Where(c => !c.Hidden)
            .Distinct()
            .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .Select(SerializeCommand);

        return new
        {
            application = new { name = app.Name, version = app.Version },
            commands
        };
    }
}
