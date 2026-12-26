using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;
using Orchestra.Component.DependencyInjection;

namespace Orchestra.Bundle.FrameworkBundle.Command;

[AsCommand("debug:container", "Displays current services and tags in the DI container")]
public class DebugContainerCommand(ContainerBuilder container) : Component.Console.Command
{
    public override Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var filter = input.GetArgument(0);

        output.WriteLine($"{"Service Type",-42} {"Lifetime",-12} {"Tags"}");
        output.WriteLine(new string('-', 105));

        foreach (var def in container.Definitions.Values.OrderBy(d => d.ServiceType.Name))
        {
            var serviceName = def.ServiceType.Name;
            if (!string.IsNullOrWhiteSpace(filter) &&
                !serviceName.Contains(filter, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var tags = def.Tags.Count > 0
                ? string.Join(", ", def.Tags.Select(t => t.Name))
                : "-";

            output.WriteLine($"{serviceName,-42} {def.Lifetime,-12} {tags}");
        }

        return Task.FromResult(Success);
    }
}