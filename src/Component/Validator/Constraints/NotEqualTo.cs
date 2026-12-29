using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class NotEqualTo(object? value) : Constraint
{
    public const string IsEqualError = "579d7420-d103-4f74-8988-acbcafc7fdc3";

    public object? Value { get; } = value;

    public string Message { get; set; } = "This value should not be equal to {{ compared_value }}.";

    public override Type ValidatedBy => typeof(NotEqualToValidator);
}