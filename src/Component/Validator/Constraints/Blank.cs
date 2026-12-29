using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class Blank : Constraint
{
    public const string NotBlankError = "183ad2de-533d-4796-a439-6d3c3852b549";

    public string Message { get; set; } = "This value should be blank.";

    public override Type ValidatedBy => typeof(BlankValidator);
}