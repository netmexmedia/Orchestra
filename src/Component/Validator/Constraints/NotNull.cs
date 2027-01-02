using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class NotNull : Constraint
{
    public const string IsNullError = "ad32d13f-c3d4-423b-909a-857b961eb720";

    public string Message { get; set; } = "This value should not be null.";

    public override Type ValidatedBy => typeof(NotNullValidator);
}