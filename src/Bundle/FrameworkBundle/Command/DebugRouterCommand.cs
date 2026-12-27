using Orchestra.Component.Console.Attribute;
using Orchestra.Component.Console.Input;
using Orchestra.Component.Console.Output;
using Orchestra.Component.Routing;
using Orchestra.Component.Routing.Loader;

namespace Orchestra.Bundle.FrameworkBundle.Command;

[AsCommand("debug:router", "Displays current routes for the application")]
public class DebugRouterCommand(RouteCollection routes) : Component.Console.Command
{
    public override Task<int> ExecuteAsync(ConsoleInput input, ConsoleOutput output, CancellationToken cancellationToken = default)
    {
        var filter = input.GetArgument(0);
        var allRoutes = routes.All()
            .Where(r => string.IsNullOrWhiteSpace(filter) ||
                        r.Name.Contains(filter, StringComparison.OrdinalIgnoreCase) ||
                        r.Path.Contains(filter, StringComparison.OrdinalIgnoreCase))
            .ToList();

        if (allRoutes.Count == 0)
        {
            output.WriteLine("No routes registered.");
            return Task.FromResult(Success);
        }

        output.WriteLine($"{"Name",-32} {"Method",-12} {"Path",-28} {"Controller"}");
        output.WriteLine(new string('-', 105));

        foreach (var route in allRoutes)
        {
            var methods = route.Methods.Count > 0 ? string.Join("|", route.Methods) : "ANY";
            var controller = route.Defaults.TryGetValue("_controller", out var ctrl) && ctrl is ControllerReference cr
                ? $"{cr.ControllerType.Name}::{cr.Method.Name}"
                : "Closure";

            output.WriteLine($"{route.Name,-32} {methods,-12} {route.Path,-28} {controller}");
        }

        return Task.FromResult(Success);
    }
    
    public override void Configure()
    {
        AddArgument("filter", required: false, description: "Filter routes by name or path");
    }
}