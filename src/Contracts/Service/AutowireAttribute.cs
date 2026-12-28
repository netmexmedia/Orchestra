namespace Orchestra.Contracts.Service;

[AttributeUsage(AttributeTargets.Parameter)]
public class AutowireAttribute(string? param = null, string? env = null, Type? service = null) : Attribute
{
    public string? Param { get; } = param;
    public string? Env { get; } = env;
    public Type? Service { get; } = service;
}