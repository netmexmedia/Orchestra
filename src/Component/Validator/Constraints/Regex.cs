using System.Text.RegularExpressions;
using Orchestra.Contracts.Validator.Attribute;

namespace Orchestra.Component.Validator.Constraints;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = true)]
public sealed class Regex(string pattern) : Constraint
{
    public const string RegexFailedError = "de1e3db3-5ed4-4941-aae4-59f3667cc3a9";

    public string Pattern { get; } = pattern;

    public string Message { get; set; } = "This value is not valid.";

    public bool Match { get; set; } = true;

    public RegexOptions Options { get; set; } = RegexOptions.None;

    public override Type ValidatedBy => typeof(RegexValidator);
}