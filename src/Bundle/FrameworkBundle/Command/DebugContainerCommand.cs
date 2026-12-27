using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;
using Orchestra.Component.DependencyInjection;

namespace Orchestra.Bundle.FrameworkBundle.Command;

[AsCommand("debug:container", "Displays current services, tags, and parameters in the DI container")]
public class DebugContainerCommand(ContainerBuilder container) : Component.Console.Command
{
    public override void Configure()
    {
        AddArgument("filter", required: false, description: "Filter services or tags by name");
        AddOption("tags", "t", "Display tagged services and their attributes");
    }

    public override Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var filter = input.GetArgument(0);
        var showTagsOnly = input.GetOption("tags");

        if (showTagsOnly)
        {
            output.WriteLine($"{"Tag",-34} {"Service Type",-38} {"Attributes"}");
            output.WriteLine(new string('-', 110));

            foreach (var def in container.Definitions.Values.OrderBy(d => d.ServiceType.Name))
            {
                foreach (var tag in def.Tags)
                {
                    if (!string.IsNullOrWhiteSpace(filter) &&
                        !tag.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) &&
                        !def.ServiceType.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    var attrs = tag.Attributes.Count > 0
                        ? string.Join(", ", tag.Attributes.Select(kv => $"{kv.Key}={kv.Value}"))
                        : "-";

                    output.WriteLine($"{tag.Name,-34} {def.ServiceType.Name,-38} {attrs}");
                }
            }

            return Task.FromResult(Success);
        }

        output.WriteLine($"{"Service Type",-38} {"Implementation",-32} {"Lifetime",-10} {"Tags"}");
        output.WriteLine(new string('-', 115));

        foreach (var def in container.Definitions.Values.OrderBy(d => d.ServiceType.Name))
        {
            var serviceName = def.ServiceType.Name;
            if (!string.IsNullOrWhiteSpace(filter) &&
                !serviceName.Contains(filter, StringComparison.OrdinalIgnoreCase) &&
                !def.ImplementationType.Name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var implName = def.ImplementationType == def.ServiceType ? "-" : def.ImplementationType.Name;
            var tags = def.Tags.Count > 0
                ? string.Join(", ", def.Tags.Select(t => t.Name))
                : "-";

            output.WriteLine($"{serviceName,-38} {implName,-32} {def.Lifetime,-10} {tags}");
        }

        return Task.FromResult(Success);
    }
}
