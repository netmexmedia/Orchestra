using Orchestra.Component.Console.Descriptor;
using Orchestra.Component.Console.Exception;
using Orchestra.Contracts.Console;

namespace Orchestra.Component.Console.Helper;

public class DescriptorHelper : Helper
{
    private readonly Dictionary<string, IDescriptor> _descriptors = new(StringComparer.OrdinalIgnoreCase);

    public override string Name => "descriptor";

    public DescriptorHelper()
    {
        Register("txt", new TextDescriptor());
        Register("json", new JsonDescriptor());
    }

    public DescriptorHelper Register(string format, IDescriptor descriptor)
    {
        _descriptors[format] = descriptor;
        return this;
    }

    public void Describe(IOutput output, object target, string format = "txt", string? describedNamespace = null, bool raw = false)
    {
        if (!_descriptors.TryGetValue(format, out var descriptor))
            throw new InvalidArgumentException($"Unsupported format \"{format}\".");

        descriptor.Describe(output, target, describedNamespace, raw);
    }
}