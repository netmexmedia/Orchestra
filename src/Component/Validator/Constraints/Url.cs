using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class Url : Constraint
{
    public const string InvalidUrlError = "57c2f2e8-182e-49f4-8d95-47d64652218c";

    public string[] Protocols { get; set; } = ["http", "https"];

    public string Message { get; set; } = "This value is not a valid URL.";

    public override Type ValidatedBy => typeof(UrlValidator);
}