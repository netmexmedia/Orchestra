using Orchestra.Component.Console;
using Orchestra.Component.DependencyInjection;
using Orchestra.Component.DependencyInjection.Compiler;

namespace Orchestra.Bundle.FrameworkBundle.DependencyInjection.Compiler;

public sealed class RegisterCommandsPass : ICompilerPass
{
    private const string NameAttribute = "name";
    private const string DescriptionAttribute = "description";

    public void Process(ContainerBuilder builder)
    {
        if (!builder.Has(typeof(ConsoleApplication)))
            return;

        var consoleApp = builder.Get<ConsoleApplication>();

        foreach (var (definition, tag) in builder.FindTaggedServiceIds(ServiceTagNames.ConsoleCommand))
        {
            if (builder.Get(definition.ServiceType) is not Component.Console.Command command)
                continue;

            var name = tag.GetAttributeOrDefault<string>(NameAttribute);
            if (name is not null)
                command.Name = name;

            var description = tag.GetAttributeOrDefault<string>(DescriptionAttribute);
            if (description is not null)
                command.Description = description;

            consoleApp.Add(command);
        }
    }
}