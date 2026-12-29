namespace Orchestra.Contracts.Validator.Attribute;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public abstract class Constraint : System.Attribute
{
    public const string DefaultGroup = "Default";

    public string[] Groups { get; set; } = [DefaultGroup];

    public object? Payload { get; set; }

    public virtual Type ValidatedBy => GetType();
}