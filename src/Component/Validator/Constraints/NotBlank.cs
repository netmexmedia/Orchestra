using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class NotBlank : Constraint
{
    public const string IsBlankError = "c1051bb4-d103-4f74-8988-acbcafc7fdc3";

    public string Message { get; set; } = "This value should not be blank.";

    public bool AllowNull { get; set; }

    public override Type ValidatedBy => typeof(NotBlankValidator);
}