namespace Orchestra.Contracts.Service;

[AttributeUsage(AttributeTargets.Parameter)]
public class AutowireAttribute(string? param = null, string? env = null) : Attribute
{
    public string? Param { get; } = param;
    public string? Env { get; } = env;
}