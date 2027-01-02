using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class Length : Constraint
{
    public const string TooShortError = "9ff3fdc4-b214-49db-8718-39c315e33d45";
    public const string TooLongError = "d94b19cc-114f-4f44-9cc4-4138e80a87b9";

    public int Min { get; set; } = -1;

    public int Max { get; set; } = -1;

    public int Exactly
    {
        get => Min == Max ? Min : -1;
        set { Min = value; Max = value; }
    }

    public string MinMessage { get; set; } = "This value is too short. It should have {{ limit }} character or more.|This value is too short. It should have {{ limit }} characters or more.";

    public string MaxMessage { get; set; } = "This value is too long. It should have {{ limit }} character or less.|This value is too long. It should have {{ limit }} characters or less.";

    public string ExactMessage { get; set; } = "This value should have exactly {{ limit }} character.|This value should have exactly {{ limit }} characters.";

    public override Type ValidatedBy => typeof(LengthValidator);
}