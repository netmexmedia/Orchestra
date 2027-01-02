using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class IsTrue : Constraint
{
    public const string NotTrueError = "26894b36-d409-443b-8e62-751268b8b384";

    public string Message { get; set; } = "This value should be true.";

    public override Type ValidatedBy => typeof(IsTrueValidator);
}