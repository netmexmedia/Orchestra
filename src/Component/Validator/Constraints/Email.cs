using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class Email : Constraint
{
    public const string InvalidFormatError = "bd79c0ab-ddba-46cc-a703-a7a4b08de310";

    public string Message { get; set; } = "This value is not a valid email address.";

    public EmailValidationMode Mode { get; set; } = EmailValidationMode.Html5;

    public override Type ValidatedBy => typeof(EmailValidator);
}