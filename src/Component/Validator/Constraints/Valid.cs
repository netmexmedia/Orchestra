using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
public sealed class Valid : Constraint
{
    public bool Traverse { get; set; } = true;

    public override Type ValidatedBy => typeof(ValidValidator);
}