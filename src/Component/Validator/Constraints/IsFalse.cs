using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class IsFalse : Constraint
{
    public const string NotFalseError = "5d74b76e-12d1-4a7d-b9b2-6c7f6f6a6b13";

    public string Message { get; set; } = "This value should be false.";

    public override Type ValidatedBy => typeof(IsFalseValidator);
}