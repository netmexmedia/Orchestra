using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class LessThan(object value) : Constraint
{
    public const string TooHighError = "279d7420-d103-4f74-8988-acbcafc7fdc3";

    public object Value { get; } = value;

    public string Message { get; set; } = "This value should be less than {{ compared_value }}.";

    public override Type ValidatedBy => typeof(LessThanValidator);
}