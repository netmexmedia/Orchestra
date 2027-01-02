using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class Range : Constraint
{
    public const string NotInRangeError = "04b91c99-a946-4221-afc5-e65ebac401eb";
    public const string TooHighError = "2d28afcb-e32e-45fb-a815-01c431a86a69";
    public const string TooLowError = "76454e69-502c-46c5-9643-f447d837c4d5";

    public double Min { get; set; } = double.NaN;

    public double Max { get; set; } = double.NaN;

    public string NotInRangeMessage { get; set; } = "This value should be between {{ min }} and {{ max }}.";

    public string MinMessage { get; set; } = "This value should be {{ limit }} or more.";

    public string MaxMessage { get; set; } = "This value should be {{ limit }} or less.";

    public override Type ValidatedBy => typeof(RangeValidator);
}