using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Descriptor;

public interface IDescriptor
{
    void Describe(IOutput output, object target, string? describedNamespace = null, bool raw = false);
}