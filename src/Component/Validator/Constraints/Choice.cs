using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class Choice(params object[] choices) : Constraint
{
    public const string NoSuchChoiceError = "8e78ee98-4999-44f4-96d3-b005cf620306";
    public const string TooFewChoicesError = "996d5a1c-93f4-4867-a9f8-66547771e81b";
    public const string TooManyChoicesError = "11f6e226-606e-4b99-8215-c49237121567";

    public IReadOnlyList<object> Choices { get; } = choices;

    public bool Multiple { get; set; }

    public int Min { get; set; } = -1;

    public int Max { get; set; } = -1;

    public string Message { get; set; } = "The value you selected is not a valid choice.";

    public string MinMessage { get; set; } = "You must select at least {{ limit }} choice.|You must select at least {{ limit }} choices.";

    public string MaxMessage { get; set; } = "You must select at most {{ limit }} choice.|You must select at most {{ limit }} choices.";

    public override Type ValidatedBy => typeof(ChoiceValidator);
}