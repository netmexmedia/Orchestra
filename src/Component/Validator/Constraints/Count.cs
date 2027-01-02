using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class Count : Constraint
{
    public const string TooFewError = "bef8e338-6e55-4a7b-9275-7a0d2e894c87";
    public const string TooManyError = "756b1212-697a-468d-9a74-08679954c627";

    public int Min { get; set; } = -1;

    public int Max { get; set; } = -1;

    public int Exactly
    {
        get => Min == Max ? Min : -1;
        set { Min = value; Max = value; }
    }

    public string MinMessage { get; set; } = "This collection should contain {{ limit }} element or more.|This collection should contain {{ limit }} elements or more.";

    public string MaxMessage { get; set; } = "This collection should contain {{ limit }} element or less.|This collection should contain {{ limit }} elements or less.";

    public string ExactMessage { get; set; } = "This collection should contain exactly {{ limit }} element.|This collection should contain exactly {{ limit }} elements.";

    public override Type ValidatedBy => typeof(CountValidator);
}