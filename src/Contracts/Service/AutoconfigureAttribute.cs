namespace Orchestra.Contracts.Service;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
public class AutoconfigureAttribute(
    string[]? tags = null,
    bool lazy = false,
    bool shared = true) : Attribute
{
    public string[] Tags { get; } = tags ?? [];
    public bool Lazy { get; } = lazy;
    public bool Shared { get; } = shared;
}