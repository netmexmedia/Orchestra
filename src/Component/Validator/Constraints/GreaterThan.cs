using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class GreaterThan(object value) : Constraint
{
    public const string TooLowError = "079d7420-d103-4f74-8988-acbcafc7fdc3";

    public object Value { get; } = value;

    public string Message { get; set; } = "This value should be greater than {{ compared_value }}.";

    public override Type ValidatedBy => typeof(GreaterThanValidator);
}