using Orchestra.Component.Console;
using Orchestra.Component.DependencyInjection;

namespace Orchestra.Bundle.FrameworkBundle.DependencyInjection;

public class RegisterCommandsPass : ICompilerPass
{
    public void Process(ContainerBuilder builder)
    {
        if (!builder.Has(typeof(ConsoleApplication)))
            return;

        var consoleApp = builder.Get<ConsoleApplication>();

        foreach (var (definition, tag) in builder.FindTaggedServiceIds("console.command"))
        {
            if (builder.Get(definition.ServiceType) is not Component.Console.Command command)
                continue;

            if (tag.Attributes.TryGetValue("name", out var n) && n is string name)
                command.Name = name;

            if (tag.Attributes.TryGetValue("description", out var d) && d is string desc)
                command.Description = desc;

            consoleApp.Add(command);
        }
    }
}